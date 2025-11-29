using System;

namespace Finale_Project.Models
{
    public class Transaction
    {
        public int Id { get; set; }

        public int AccountId { get; set; }
        public int BookId { get; set; }

        public int Quantity { get; set; }
        public decimal TotalAmount { get; set; }

        public DateTime TransactionDate { get; set; }

        public string Source { get; set; }

        public User Account { get; set; }
        public Book Book { get; set; }
    }
}
