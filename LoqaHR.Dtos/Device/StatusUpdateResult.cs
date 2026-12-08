namespace LoqaHR.Dtos.Device
{
    public class StatusUpdateResult
    {
        public string UserStatus { get; set; } = "active";

        public string Status { get; set; }

        public string CheckInAt { get; set; }

        public string CheckOutAt { get; set; }

    }
}
