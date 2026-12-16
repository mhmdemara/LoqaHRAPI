namespace LoqaHR.Dtos.RequestTypes
{
    /// <summary>Resignation type row returned by ResignationType/getall and ResignationType/getbyid.</summary>
    public class ResignationTypeDetailsDto : UpdateResignationType
    {
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateResignationType : CreateResignationType
    {
        public int Id { get; set; }
    }

    public class CreateResignationType
    {
        public string Name { get; set; } = "";

        /// <summary>D365 code: the loan payroll code (loans) / the end-of-service type (resignations). Needed to send approved requests to D365.</summary>
        public string? ErpCode { get; set; }
    }
}
