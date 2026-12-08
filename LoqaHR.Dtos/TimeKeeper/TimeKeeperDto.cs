using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.TimeKeeper
{
    public class SalaryCertificateDTO
    {
        public int Id { get; set; }
        public string ScheduleName {  get; set; }
        public string UserName { get; set; }

    }
    public class CreateTimeKeeper
    {
        public int ScheduleID { get; set; }
        public int UserId { get; set; }
    }
    public class UpdateTimeKeeper : CreateTimeKeeper
    {
        public int Id { get; set; }
    }
}
