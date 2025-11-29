using Finale_Project.Models;

namespace Finale_Project.ViewModels
{
    public class Home
    {
        public List<Book> NewBooks { get; set; } = new();
        public List<Book> TrendingBooks { get; set; } = new();
        public List<Book>? HeroSlides { get; set; }
    }
}
