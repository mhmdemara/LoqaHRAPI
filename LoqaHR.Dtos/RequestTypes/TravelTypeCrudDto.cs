namespace LoqaHR.Dtos.RequestTypes
{
    /// <summary>Travel type row returned by TravelType/getall and TravelType/getbyid.</summary>
    public class TravelTypeDetailsDto : UpdateTravelType
    {
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateTravelType : CreateTravelType
    {
        public int Id { get; set; }
    }

    public class CreateTravelType
    {
        public string TravelTo { get; set; } = "";
        public string? TravelToERPCode { get; set; } = "";
    }
}
