using Finale_Project.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Finale_Project.Controllers
{
    public class SaleController : Controller
    {
        private readonly BookstoreContext _context;

        public SaleController(BookstoreContext context)
        {
            _context = context;
        }

        public IActionResult Sale(int? month, int? year)
        {
            var query = _context.Transactions
                .Include(t => t.Book)
                .AsQueryable();

            if (month.HasValue)
                query = query.Where(t => t.TransactionDate.Month == month.Value);

            if (year.HasValue)
                query = query.Where(t => t.TransactionDate.Year == year.Value);

            var groupedSales = query
                .GroupBy(t => new { t.TransactionDate.Year, t.TransactionDate.Month })
                .Select(g => new Sale
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalRevenue = g.Sum(t => t.TotalAmount),
                    Transactions = g
                        .GroupBy(t => t.BookId)
                        .Select(bg => new Transaction
                        {
                            BookId = bg.Key,
                            Quantity = bg.Sum(x => x.Quantity),
                            TotalAmount = bg.Sum(x => x.TotalAmount),
                            TransactionDate = bg.Max(x => x.TransactionDate),
                            Source = "Cart Checkout",
                            Book = bg.FirstOrDefault().Book
                        })
                        .ToList()
                })
                .OrderByDescending(s => s.Year)
                .ThenByDescending(s => s.Month)
                .ToList();

            ViewBag.SelectedMonth = month;
            ViewBag.SelectedYear = year;

            return View(groupedSales);
        }
    }
}
