namespace LoqaHR.Dtos.RequestTypes
{
    /// <summary>Expense type row returned by ExpenseType/getall and ExpenseType/getbyid.</summary>
    public class ExpenseTypeDetailsDto : UpdateExpenseType
    {
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateExpenseType : CreateExpenseType
    {
        public int Id { get; set; }
    }

    public class CreateExpenseType
    {
        public string Name { get; set; } = "";
        public bool IsImgRequired { get; set; }
    }
}
