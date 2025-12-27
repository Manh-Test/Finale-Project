namespace Finale_Project.Models
{
    public partial class Book
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string? Author { get; set; }
        public string? Genre { get; set; }
        public string? Description { get; set; }
        public decimal? Price { get; set; }
        public decimal? SalePrice { get; set; }
        public bool OnSale { get; set; } = false;
        public int? Stock { get; set; }
        public string? CoverImagePath { get; set; }
        public DateOnly? PublishedDate { get; set; }
        public DateTime? UploadDate { get; set; }
        public int ClickCount { get; set; } = 0;
        public string?Slug { get; set; } = null!;

        public virtual ICollection<Cart> Carts { get; set; } = new List<Cart>();
        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
