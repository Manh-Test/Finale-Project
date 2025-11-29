
using Finale_Project.Models;

namespace Finale_Project.ViewModels
{
    public class BuyNowViewModel
    {
        public Book Book { get; set; }
        public int Quantity { get; set; }
        public decimal TotalAmount => Book != null ? Book.Price.Value * Quantity : 0;
    }
}
