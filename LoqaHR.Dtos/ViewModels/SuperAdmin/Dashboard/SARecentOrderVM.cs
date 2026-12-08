using LoqaHR.Access.Models;

namespace LoqaHR.Dtos.ViewModels.SuperAdmin.Dashboard
{
    public class SARecentOrderVM
    {
        public string OrderId { get; set; }

        public string PurchaseDate { get; set; }

        public string Plan { get; set; }

        public decimal Amount { get; set; }

        public OrderStatus Status { get; set; }
    }
}
