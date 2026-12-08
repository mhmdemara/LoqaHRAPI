namespace LoqaHR.Dtos.Loan
{
    public class LoanRequestDTO
    {
        public int Id { get; set; }

        public string TransDate { get; set; }
        public string LoanType { get; set; }

        public string Comments { get; set; }

        public string Status { get; set; }

        public decimal Amount { get; set; }

        public decimal LoanPeriod { get; set; }
        public decimal RemainingAmount { get; set; }

        public decimal DeductedAmount { get; set; }

        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }
    }

    public class CreateLoanRequest
    {
        public string TransDate { get; set; }
        public decimal Amount { get; set; }

        public decimal DeductedAmount { get; set; }
        public int LoanTypeId { get; set; }
        public int UserId { get; set; }

        public string? Comments { get; set; }
    }
}
