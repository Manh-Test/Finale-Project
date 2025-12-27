namespace Finale_Project.Models
{
    public class BalanceTopup
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string Provider { get; set; }
        public string Reference { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}