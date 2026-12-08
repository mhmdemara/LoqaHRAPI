using LoqaHR.Access.Enum;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Todo
{
    public class ToDoDto
    {
        public int Id { get; set; }
        public string TaskDate {  get; set; }

        public string Notes { get; set; }
        public string WorkflowState { get; set; }

        public bool IsCompleted { get; set; } = false;

        public bool IsApproved { get; set; } = false;
        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }

    }
    public class CreateTodoRequest
    {
        public string TaskDate { get; set; }

        public string Notes { get; set; }
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
    }
    public class TodoRequeststatus
    {

        public bool IsCompleted { get; set; } = false;

        public bool IsApproved { get; set; } = false;
    }

    public class UpdateTodoRequest : CreateTodoRequest
    {
        public int Id { get; set; }
    }
}
