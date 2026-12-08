using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using LoqaHR.Access.Models.RequestsType;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class TravelRequestModel : BaseModel
    {
        [Display(Name = "Travel Date")]
        public DateTime TravelDate { get; set; }

        [Display(Name = "Travel To Date")]
        public DateTime TravelToDate { get; set; }

        [ForeignKey(nameof(TravelTypeModel))]

        public int TravelToID { get; set; }

        public bool? TicketReservation { get; set; } = false;

        public bool? HouseReservation { get; set; } = false;

        // public int? TravelDays { get; set; } = 0;
        public bool? IsIntegrated { get; set; } = false;

        public int TravelDays
        {
            get
            {
                TimeSpan difference = TravelToDate - TravelDate;
                return difference.Days; 
            }
        }

        [Display(Name = "Travel Type")]
        public TravelTypeModel TravelTo { get; set; }
        [StringLength(300)]
        public string? Comments { get; set; }

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }
        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }
        public RequestStatus Status { get; set; }

    }
}
