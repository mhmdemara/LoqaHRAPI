using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Dtos.Employee;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Employee
{
    /// <summary>
    /// An employee's salary on a date, from the contract active that day (salary lines by code).
    /// Deductions that apply to the basic salary only use <see cref="EmployeeSalaryDto.BasicSalary"/>
    /// (the line of the code flagged IsBasic); the others use the total.
    /// </summary>
    public interface IEmployeeSalary
    {
        /// <summary>Null when the employee has no active contract with salary details that day.</summary>
        Task<EmployeeSalaryDto?> GetAsync(int userId, DateTime? date = null);

        /// <summary>Basic salary on the date (contract basic line, else the employee's BaseSalary field, else 0).</summary>
        Task<decimal> GetBasicSalaryAsync(int userId, DateTime? date = null);
    }

    public class EmployeeSalaryService : IEmployeeSalary
    {
        private readonly AppDbContext _db;

        public EmployeeSalaryService(AppDbContext db) => _db = db;

        public async Task<EmployeeSalaryDto?> GetAsync(int userId, DateTime? date = null)
        {
            var day = (date ?? DateTime.Now).Date;
            var contractId = await _db.EmployeeContracts.AsNoTracking()
                .Where(c => c.UserId == userId && c.StartDate <= day && (c.EndDate == null || c.EndDate >= day))
                .OrderByDescending(c => c.Status == ContractStatus.Active).ThenByDescending(c => c.StartDate)
                .Select(c => (int?)c.Id).FirstOrDefaultAsync();
            if (contractId == null) return null;

            var lines = await _db.EmployeeContractSalaryLines.AsNoTracking()
                .Where(l => l.ContractId == contractId)
                .OrderByDescending(l => l.SalaryCode!.IsBasic).ThenBy(l => l.SalaryCode!.SortOrder)
                .Select(l => new SalaryLineDto { SalaryCodeId = l.SalaryCodeId, Code = l.SalaryCode!.Code, Name = l.SalaryCode.Name, IsBasic = l.SalaryCode.IsBasic, Amount = l.Amount })
                .ToListAsync();
            if (lines.Count == 0) return null;
            var basic = lines.Where(l => l.IsBasic).Sum(l => l.Amount);
            var total = lines.Sum(l => l.Amount);
            return new EmployeeSalaryDto
            {
                UserId = userId,
                ContractId = contractId,
                BasicSalary = basic,
                AllowancesTotal = total - basic,
                TotalSalary = total,
                Lines = lines,
            };
        }

        public async Task<decimal> GetBasicSalaryAsync(int userId, DateTime? date = null)
        {
            var salary = await GetAsync(userId, date);
            if (salary != null && salary.Lines.Any(l => l.IsBasic)) return salary.BasicSalary;
            return await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.BaseSalary).FirstOrDefaultAsync() ?? 0;
        }
    }
}
