namespace Finale_Project.Models
{
    public class Sale
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<Transaction> Transactions { get; set; }
    }

}
