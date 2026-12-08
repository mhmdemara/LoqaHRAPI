using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Permission;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace LoqaHR.Dtos.Training
{
    public class TrainingRequestDto
    {
        public int Id { get; set; }
        public string TransDate { get; set; }
        public string CourseName { get; set; }
        public string TrainerName { get; set; }
        public string TrainingType { get; set; }
        public string Comments { get; set; }
        public string Status { get; set; }
        public string CreatedOn { get; set; }
        public string ApprovedBy { get; set; }
        public string ApprovedOn { get; set; }
        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }
        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class FirstTrainingRequestDto : TrainingRequestDto
    {
        public List<StepsDto?> Steps { get; set; }
    }
    public class CreateTrainingRequest
    {
        public string TransDate { get; set; }


        [StringLength(50)]
        public string? TrainerName { get; set; }

        [StringLength(50)]
        public string? CourseName { get; set; }

        public int TrainingTypeID { get; set; }
        public string? Comments { get; set; }
    }
    public class UpdateTrainingRequest : CreateTrainingRequest
    {
        public int Id { get; set; }
    }
}
