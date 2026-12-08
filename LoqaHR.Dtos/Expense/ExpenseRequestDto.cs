

using LoqaHR.Dtos.ExitVisa;
using LoqaHR.Dtos.Leave;

namespace LoqaHR.Dtos.Expense
{
    public class ExpenseRequestDto
    {
        public int Id { get; set; }

        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }
        public string Date { get; set; }

        public string Type { get; set; }

        public decimal ActualAmount { get; set; }

        public decimal? ApprovedAmount { get; set; }

        public string Status { get; set; }

        public string CreatedAt { get; set; }

        public string ApprovedBy { get; set; }
    }

    public class FirstExpenseRequestDto : ExpenseRequestDto
    {
        public List<StepsDto?> Steps { get; set; }
    }
    
    public class CreateExpenseRequest
    {
        public string? Date { get; set; }

        public double? Amount { get; set; }

        public int? TypeId { get; set; }

        public string Comments { get; set; }
    }
}
