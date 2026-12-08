using LoqaHR.Dtos.Leave;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Travel
{
    public class TravelRequestDto : UpdateTravelRequest
    {
        public string TravelTo { get; set; }
        public string Status { get; set; }
        public string CreatedOn { get; set; }
        public string ApprovedBy { get; set; }
        public string ApprovedOn { get; set; }

        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }
    }
    public class FirstTravelRequestDto : TravelRequestDto
    {
        public List<StepsDto> Steps { get; set; }
    }
    public class CreateTravelRequest
    {
        public string TravelDate { get; set; }

        public string TravelToDate { get; set; }

        public int? TravelDays { get; set; } = 0;
        public int TravelToID { get; set; }


        public bool? TicketReservation { get; set; } = false;

        public bool? HouseReservation { get; set; } = false;
        [StringLength(300)]
        public string Comments { get; set; }

        public int? UserId { get; set; } = 0;
    }
    public class UpdateTravelRequest : CreateTravelRequest
    {
        public int Id { get; set; }
    }
}
