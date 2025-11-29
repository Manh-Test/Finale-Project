using Finale_Project.Models;
using Finale_Project.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Linq;

namespace Finale.Controllers
{
    public class HomeController : Controller
    {
        private readonly BookstoreContext _context;

        public HomeController(BookstoreContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "admin")
            {
                return View("AdminIndex");
            }

            var model = new Home
            {
                NewBooks = _context.Books
                    .OrderByDescending(b => b.UploadDate)
                    .Take(6)
                    .ToList(),

                TrendingBooks = _context.Books
                    .OrderByDescending(b => b.ClickCount)
                    .Take(6)
                    .ToList(),

                HeroSlides = _context.Books
                    .OrderBy(b => Guid.NewGuid()) 
                    .Take(4)
                    .ToList()
            };
            return View(model);
        }
    }
}
