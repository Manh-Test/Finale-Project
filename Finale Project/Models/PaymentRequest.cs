namespace Finale_Project.Models
{
    public class PaymentRequest
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public decimal Amount { get; set; }
        public DateTime RequestTime { get; set; }
        public DateTime ExpireTime { get; set; }
        public string Status { get; set; }

        public User User { get; set; }
    }

}
