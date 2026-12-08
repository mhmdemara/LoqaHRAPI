using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.WorkerCourses
{
    public class WorkerCoursesRequestDto
    {
        public int Id { get; set; }
        public string? StartDate { get; set; }
        public string? WorkerName { get; set; }
        public string? EndDate { get; set; }
        public string? CourseName { get; set; }
        public string? Description { get; set; }
        public string? Location { get; set; }
        public string? CreatedOn { get; set; }
        public string? ApprovedBy { get; set; }
        public string? ApprovedOn { get; set; }
    }

    public class CreateWorkerCoursesRequest
    {
        [Display(Name = "Start Date Date")]
        public string StartDate { get; set; }

        [Display(Name = "End Date Date")]
        public string EndDate { get; set; }
        public int CourseId { get; set; }

        [StringLength(50)]
        public string? Description { get; set; }

        [StringLength(60)]
        public string? Location { get; set; }
    }
    public class UpdateWorkerCoursesRequest : CreateWorkerCoursesRequest
    {
        public int Id { get; set; }
    }
}
