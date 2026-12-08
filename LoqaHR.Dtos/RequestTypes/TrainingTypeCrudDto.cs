namespace LoqaHR.Dtos.RequestTypes
{
    /// <summary>Training type row returned by TrainingType/getall and TrainingType/getbyid.</summary>
    public class TrainingTypeDetailsDto : UpdateTrainingType
    {
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateTrainingType : CreateTrainingType
    {
        public int Id { get; set; }
    }

    public class CreateTrainingType
    {
        public string Name { get; set; } = "";
    }
}
