namespace LoqaHR.Dtos.RequestTypes
{
    /// <summary>Loan type row returned by LoanType/getall and LoanType/getbyid.</summary>
    public class LoanTypeDetailsDto : UpdateLoanType
    {
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateLoanType : CreateLoanType
    {
        public int Id { get; set; }
    }

    public class CreateLoanType
    {
        public string Name { get; set; } = "";

        /// <summary>D365 code: the loan payroll code (loans) / the end-of-service type (resignations). Needed to send approved requests to D365.</summary>
        public string? ErpCode { get; set; }
    }
}
