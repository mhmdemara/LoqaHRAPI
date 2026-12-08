using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.RequestsType
{
    public class DocumentTypeModel : BaseModel
    {
        public DocumentTypeModel(string name)
        {
            Name = name;
        }

        [Required(ErrorMessage = "Document Type Name is required")]
        [StringLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string Name { get; set; }

        //  public ICollection<DocumentRequestModel> DocumentRequest { get; set; }
    }
}
