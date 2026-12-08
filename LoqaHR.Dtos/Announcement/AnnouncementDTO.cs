namespace LoqaHR.Dtos.Announcement
{
    public class AnnouncementDTO : UpdateAnnouncement
    {
    }

    public class CreateAnnouncement
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string PictureURL { get; set; }

        public bool HasDetails { get; set; } = true;

        public bool IsActive { get; set; } = true;

        public bool HasPublished { get; set; } = false;
        public bool? SendEmail { get; set; } = false;
    }

    public class UpdateAnnouncement : CreateAnnouncement
    {
        public int Id { get; set; }
    }

}
