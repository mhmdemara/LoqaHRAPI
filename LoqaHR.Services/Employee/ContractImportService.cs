using System.Globalization;
using ClosedXML.Excel;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Dtos.Employee;
using LoqaHR.Services.Attendance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Employee
{
    /// <summary>
    /// Contracts from Excel: a template with one row per contract and one column per salary code, then
    /// validate (nothing is saved) or import. Every row goes through the same rules as the contract screen;
    /// an import saves all rows or none.
    /// </summary>
    public interface IContractImport
    {
        Task<byte[]> TemplateAsync();

        /// <param name="apply">false = validate only (everything is rolled back).</param>
        Task<ResponseDTO> ImportAsync(Stream file, bool apply, int currentUserId);
    }

    public class ContractImportService : IContractImport
    {
        public const string SheetName = "Contracts";
        public const int MaxRows = 2000;

        private static readonly (string Key, string Label)[] Columns =
        {
            ("EmployeeCode", "رقم الموظف / Employee code *"),
            ("ContractNumber", "رقم العقد / Contract number *"),
            ("Kind", "نوع العقد / Type (Limited | Unlimited)"),
            ("StartDate", "تاريخ البداية / Start date * (yyyy-mm-dd)"),
            ("EndDate", "تاريخ النهاية / End date (yyyy-mm-dd)"),
            ("ProbationDays", "فترة التجربة (أيام) / Probation days"),
            ("JobTitle", "المسمى الوظيفي / Job title"),
            ("LeaveType", "نوع الإجازة السنوية / Annual leave type"),
            ("Notes", "ملاحظات / Notes"),
        };

        private readonly AppDbContext _db;
        private readonly IEmployeeRecordsService _records;

        public ContractImportService(AppDbContext db, IEmployeeRecordsService records)
        {
            _db = db;
            _records = records;
        }

        // ------------------------------------------------------------------ template

        public async Task<byte[]> TemplateAsync()
        {
            if (_db.CurrentTenantId is int t && t > 0) await SalaryCodeRepo.EnsureDefaultsAsync(_db, t);
            var codes = await ActiveCodesAsync();
            var leaveTypes = await _db.LeaveTypes!.AsNoTracking().OrderBy(l => l.Name).Select(l => l.Name).ToListAsync();

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add(SheetName);
            ws.RightToLeft = true;
            var col = 1;
            foreach (var (key, label) in Columns)
            {
                ws.Cell(1, col).Value = key;
                ws.Cell(2, col).Value = label;
                col++;
            }
            foreach (var c in codes)
            {
                ws.Cell(1, col).Value = c.Code;
                ws.Cell(2, col).Value = c.Name + (c.IsBasic ? " (الأساسي / basic) *" : "");
                ws.Column(col).Style.NumberFormat.Format = "#,##0.00";
                col++;
            }
            var last = col - 1;
            ws.Range(1, 1, 1, last).Style.Font.FontColor = XLColor.Gray;
            ws.Range(1, 1, 1, last).Style.Font.FontSize = 9;
            ws.Range(2, 1, 2, last).Style.Font.Bold = true;
            ws.Range(2, 1, 2, last).Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F3F1");
            ws.Range(2, 1, 2, last).Style.Alignment.WrapText = true;
            ws.Row(2).Height = 32;
            ws.Column(4).Style.NumberFormat.Format = "yyyy-mm-dd";
            ws.Column(5).Style.NumberFormat.Format = "yyyy-mm-dd";
            ws.Columns(1, last).Width = 18;
            ws.SheetView.FreezeRows(2);

            // lists for the drop-downs
            var lists = wb.Worksheets.Add("Lists");
            lists.Cell(1, 1).Value = "Kind";
            lists.Cell(2, 1).Value = "Limited";
            lists.Cell(3, 1).Value = "Unlimited";
            lists.Cell(1, 2).Value = "LeaveType";
            for (var i = 0; i < leaveTypes.Count; i++) lists.Cell(i + 2, 2).Value = leaveTypes[i];
            lists.Cell(1, 3).Value = "Salary code";
            lists.Cell(1, 4).Value = "Name";
            for (var i = 0; i < codes.Count; i++)
            {
                lists.Cell(i + 2, 3).Value = codes[i].Code;
                lists.Cell(i + 2, 4).Value = codes[i].Name + (codes[i].IsBasic ? " (basic)" : "");
            }
            lists.Columns(1, 4).AdjustToContents();
            ws.Range(3, 3, MaxRows + 2, 3).CreateDataValidation().List(lists.Range(2, 1, 3, 1), true);
            if (leaveTypes.Count > 0)
                ws.Range(3, 8, MaxRows + 2, 8).CreateDataValidation().List(lists.Range(2, 2, leaveTypes.Count + 1, 2), true);

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        // ------------------------------------------------------------------ import

        public async Task<ResponseDTO> ImportAsync(Stream file, bool apply, int currentUserId)
        {
            List<ImportRow> rows;
            try
            {
                rows = await ReadAsync(file);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return ResponseDTO.Error("The file could not be read: use the Excel template (.xlsx)");
            }
            if (rows.Count == 0) return ResponseDTO.Error("The file has no contracts (rows start on line 3 of the template)");
            if (rows.Count > MaxRows) return ResponseDTO.Error($"At most {MaxRows} contracts per file");

            // file-level checks
            foreach (var dup in rows.Where(r => r.Dto.ContractNumber != null).GroupBy(r => r.Dto.ContractNumber!.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                foreach (var r in dup) r.Errors.Add("The contract number is repeated in the file");

            // every row through the contract rules, in one transaction: kept only when all rows pass and apply = true
            var strategy = _db.Database.CreateExecutionStrategy();
            var created = 0;
            await strategy.ExecuteAsync(async () =>
            {
                created = 0;
                foreach (var r in rows) r.Errors.RemoveAll(e => e.StartsWith("·"));   // retry: drop the row results of the previous try
                await using var tx = await _db.Database.BeginTransactionAsync();
                foreach (var r in rows.Where(r => r.Errors.Count == 0))
                {
                    var res = await _records.SaveContract(r.Dto, currentUserId);
                    if (res.IsSuccess) created++;
                    else r.Errors.AddRange(Messages(res).Select(m => "· " + m));
                }
                var ok = rows.All(r => r.Errors.Count == 0);
                if (apply && ok) await tx.CommitAsync();
                else await tx.RollbackAsync();
                _db.ChangeTracker.Clear();
            });

            var valid = rows.Count(r => r.Errors.Count == 0);
            var allOk = valid == rows.Count;
            var result = new ContractImportResultDto
            {
                Total = rows.Count,
                Valid = valid,
                Created = apply && allOk ? created : 0,
                Applied = apply && allOk,
                Rows = rows.Select(r => new ContractImportRowDto
                {
                    Row = r.Row,
                    EmployeeCode = r.EmployeeCode,
                    ContractNumber = r.Dto.ContractNumber,
                    Errors = r.Errors.Select(e => e.TrimStart('·', ' ')).ToList(),
                }).ToList(),
            };
            if (apply && !allOk) return ResponseDTO.ErrorData("Nothing was imported: fix the rows with errors and upload the file again", result);
            return ResponseDTO.Succeeded(apply ? $"{created} contracts imported" : "Checked", result);
        }

        private static IEnumerable<string> Messages(ResponseDTO r)
        {
            if (r.Data is IEnumerable<string> list && list.Any()) return list;
            return new[] { string.IsNullOrWhiteSpace(r.Message) ? "Not valid" : r.Message };
        }

        private sealed class ImportRow
        {
            public int Row { get; init; }
            public string? EmployeeCode { get; init; }
            public SaveEmployeeContract Dto { get; } = new();
            public List<string> Errors { get; } = new();
        }

        private async Task<List<ImportRow>> ReadAsync(Stream file)
        {
            using var wb = new XLWorkbook(file);
            var ws = wb.Worksheets.FirstOrDefault(w => w.Name.Equals(SheetName, StringComparison.OrdinalIgnoreCase)) ?? wb.Worksheet(1);
            var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var lastCol = ws.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
            for (var c = 1; c <= lastCol; c++)
            {
                var key = ws.Cell(1, c).GetString().Trim();
                if (key.Length > 0 && !header.ContainsKey(key)) header[key] = c;
            }
            if (!header.ContainsKey("EmployeeCode") || !header.ContainsKey("ContractNumber"))
                throw new InvalidDataException("Not the contracts template");

            var codes = await _db.SalaryCodes.AsNoTracking().ToListAsync();
            var salaryCols = codes.Where(c => header.ContainsKey(c.Code)).Select(c => (Code: c, Col: header[c.Code])).ToList();
            var leaveTypes = await _db.LeaveTypes!.AsNoTracking().Select(l => new { l.Id, l.Name }).ToListAsync();

            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            var employeeCodes = new List<string>();
            var result = new List<ImportRow>();
            for (var rowNo = 3; rowNo <= lastRow; rowNo++)
            {
                string Get(string key) => header.TryGetValue(key, out var c) ? ws.Cell(rowNo, c).GetFormattedString().Trim() : "";
                DateTime? Date(string key)
                {
                    if (!header.TryGetValue(key, out var c)) return null;
                    var cell = ws.Cell(rowNo, c);
                    if (cell.DataType == XLDataType.DateTime) return cell.GetDateTime().Date;
                    if (cell.DataType == XLDataType.Number && cell.GetDouble() is var n && n > 20000 && n < 80000) return DateTime.FromOADate(n).Date;
                    return TimeRequestHelpers.ParseDate(cell.GetString());
                }

                var empCode = Get("EmployeeCode");
                var number = Get("ContractNumber");
                if (empCode.Length == 0 && number.Length == 0) continue;
                var r = new ImportRow { Row = rowNo, EmployeeCode = empCode };
                var d = r.Dto;
                d.ContractNumber = number;

                if (empCode.Length == 0) r.Errors.Add("Employee code is required");
                else employeeCodes.Add(empCode);

                var start = Date("StartDate");
                var end = Date("EndDate");
                if (Get("StartDate").Length > 0 && start == null) r.Errors.Add("Start date is not a date (yyyy-mm-dd)");
                if (Get("EndDate").Length > 0 && end == null) r.Errors.Add("End date is not a date (yyyy-mm-dd)");
                d.StartDate = start?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                d.EndDate = end?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                var kind = Get("Kind").ToLowerInvariant();
                d.Kind = kind switch
                {
                    "limited" or "محدد" or "محدد المدة" => ContractKind.Limited,
                    "unlimited" or "غير محدد" or "غير محدد المدة" => ContractKind.Unlimited,
                    "" => end.HasValue ? ContractKind.Limited : ContractKind.Unlimited,
                    _ => (ContractKind)(-1),
                };
                if ((int)d.Kind < 0) r.Errors.Add("Type must be Limited or Unlimited");

                var prob = Get("ProbationDays");
                if (prob.Length == 0) d.ProbationDays = 0;
                else if (int.TryParse(prob, NumberStyles.Integer, CultureInfo.InvariantCulture, out var p)) d.ProbationDays = p;
                else r.Errors.Add("Probation days must be a whole number");

                d.JobTitle = Get("JobTitle");
                d.Notes = Get("Notes");

                var leave = Get("LeaveType");
                if (leave.Length > 0)
                {
                    var lt = leaveTypes.FirstOrDefault(l => string.Equals(l.Name.Trim(), leave, StringComparison.OrdinalIgnoreCase))
                             ?? (int.TryParse(leave, out var lid) ? leaveTypes.FirstOrDefault(l => l.Id == lid) : null);
                    if (lt == null) r.Errors.Add($"Leave type \"{leave}\" not found");
                    else d.LeaveTypeId = lt.Id;
                }

                d.SalaryLines = new List<SalaryLineInput>();
                foreach (var (code, colNo) in salaryCols)
                {
                    var cell = ws.Cell(rowNo, colNo);
                    if (cell.IsEmpty()) continue;
                    decimal amount;
                    if (cell.DataType == XLDataType.Number) amount = (decimal)cell.GetDouble();
                    else if (!decimal.TryParse(cell.GetString().Replace(",", "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
                    {
                        r.Errors.Add($"{code.Code}: \"{cell.GetString()}\" is not an amount");
                        continue;
                    }
                    amount = decimal.Round(amount, 2);
                    if (amount == 0) continue;
                    d.SalaryLines.Add(new SalaryLineInput { SalaryCodeId = code.Id, Amount = amount });
                }
                result.Add(r);
            }

            // employee codes -> ids
            var distinct = employeeCodes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var users = await _db.Users.AsNoTracking().Where(u => distinct.Contains(u.UniqueId!)).Select(u => new { u.Id, u.UniqueId }).ToListAsync();
            foreach (var r in result.Where(r => !string.IsNullOrEmpty(r.EmployeeCode)))
            {
                var u = users.FirstOrDefault(x => string.Equals(x.UniqueId, r.EmployeeCode, StringComparison.OrdinalIgnoreCase));
                if (u == null) r.Errors.Add($"Employee \"{r.EmployeeCode}\" not found");
                else r.Dto.UserId = u.Id;
            }
            return result;
        }

        private Task<List<SalaryCodeModel>> ActiveCodesAsync() =>
            _db.SalaryCodes.AsNoTracking().Where(c => c.IsActive).OrderByDescending(c => c.IsBasic).ThenBy(c => c.SortOrder).ThenBy(c => c.Code).ToListAsync();
    }
}
