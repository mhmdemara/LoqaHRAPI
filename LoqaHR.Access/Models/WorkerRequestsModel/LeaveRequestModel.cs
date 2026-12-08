using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.RequestsType;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class LeaveRequestModel : BaseModel
    {
        [Display(Name = "From Date")]
        public DateTime FromDate { get; set; }
        [Display(Name = "To Date")]
        public DateTime ToDate { get; set; }

        [ForeignKey(nameof(LeaveType))]

        public int LeaveTypeId { get; set; }

        public int DeductedDays { get; set; } = 0;

        public int? NewDeductedDays { get; set; } = 0;

        [Display(Name = "Leave Type")]
        public LeaveTypeModel LeaveType { get; set; }
        public string? Document { get; set; }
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

        public bool? IsIntegrated { get; set; } = false;

        public bool? IsCanceled { get; set; } = false;

        public bool? IsCanceledIntegrated { get; set; } = false;
        public int TotalDays
        {
            get
            {
                int _deduct = 0;
                int totalDays = this.ToDate.Subtract(this.FromDate).Days;
                if(this.LeaveType != null && LeaveType.WorkingDaysOnly == true)
                {
                    DateTime _newEndDate = this.FromDate;
                    while(this.ToDate >= _newEndDate)
                    {
                        if (_newEndDate.DayOfWeek == DayOfWeek.Friday || _newEndDate.DayOfWeek == DayOfWeek.Saturday)
                        {
                            _deduct += 1;
                        }
                        _newEndDate = _newEndDate.AddDays(1);
                    }

                    
                }
                return totalDays - _deduct;
            }
        }

        public int TotalAcualDays
        {
            get
            {
                int totalDays = 0;
                totalDays = this.ToDate.Subtract(this.FromDate).Days + 1;
                return totalDays;
            }
        }
    }
}
