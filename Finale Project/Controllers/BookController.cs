using Finale_Project.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Finale_Project.Controllers
{
    public class BooksController : Controller
    {
        private readonly BookstoreContext _context;

        public BooksController(BookstoreContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "admin")
            {
                return RedirectToAction("Login", "Account");
            }
            var books = _context.Books.ToList();
            return View(books);
        }

        public IActionResult Create()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "admin")
            {
                return RedirectToAction("Login", "Account");
            }
            return View();
        }

        [HttpPost]
        public IActionResult Create(Book book, IFormFile? image)
        {
            if (ModelState.IsValid)
            {
                if (image != null)
                {
                    book.CoverImagePath = ImageHelper.SaveImage(image, "images/books");
                }

                book.UploadDate = DateTime.Now;

                _context.Books.Add(book);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(book);
        }
        public IActionResult Edit(int id)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "admin")
            {
                return RedirectToAction("Login", "Account");
            }

            var book = _context.Books.Find(id);
            if (book == null)
                return NotFound();

            var genreList = new List<string>
    {
        "Fantasy", "Science Fiction", "Mystery", "Thriller", "Romance", "Historical",
        "Horror", "Non-Fiction", "Biography", "Self-Help", "Poetry", "Young Adult",
        "Children", "Adventure", "Classic", "Drama", "Comics", "Graphic Novel"
    };

            ViewBag.Genres = genreList;

            return View(book);
        }


        [HttpPost]
        public IActionResult Edit(Book book, IFormFile? image)
        {
            if (ModelState.IsValid)
            {
                var existingBook = _context.Books.Find(book.Id);
                if (existingBook == null)
                    return NotFound();

                if (image != null)
                {
                    existingBook.CoverImagePath = ImageHelper.SaveImage(image, "images/books");
                }

                existingBook.Title = book.Title;
                existingBook.Author = book.Author;
                existingBook.Genre = book.Genre;
                existingBook.Description = book.Description;
                existingBook.Price = book.Price;
                existingBook.SalePrice = book.SalePrice;
                existingBook.Stock = book.Stock;
                existingBook.PublishedDate = book.PublishedDate;

                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(book);
        }

        public IActionResult Delete(int id)
        {
            var book = _context.Books
                .Include(b => b.Reviews) 
                .FirstOrDefault(b => b.Id == id);

            if (book == null)
            {
                return NotFound();
            }

            _context.Reviews.RemoveRange(book.Reviews);
            _context.Books.Remove(book);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        public IActionResult ToggleSale(int id)
        {
            var book = _context.Books.Find(id);
            if (book == null)
                return NotFound();
            book.OnSale = !book.OnSale;
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
        public IActionResult Shop(string? genre, string? search)
        {
            var genres = _context.Books
                .Select(b => b.Genre)
                .Where(g => g != null)
                .Distinct()
                .ToList();

            var books = _context.Books
                .Where(b => b.OnSale &&
                       (string.IsNullOrEmpty(genre) || b.Genre == genre) &&
                       (string.IsNullOrEmpty(search) || b.Title.Contains(search)))
                .ToList();

            ViewBag.Genres = genres;
            ViewBag.SelectedGenre = genre;
            ViewBag.Search = search;

            return View("Shop", books);
        }

        public IActionResult Details(int id)
        {
            var book = _context.Books.FirstOrDefault(b => b.Id == id);

            book.ClickCount++;
            _context.SaveChanges();

            var reviews = _context.Reviews
                .Include(r => r.User) 
                .Where(r => r.BookId == id)
                .ToList();

            ViewBag.Reviews = reviews;

            return View(book);
        }

        [HttpPost]
        public IActionResult SubmitReview(int bookId, int rating, string comment)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = int.Parse(userIdClaim.Value);

            var review = new Review
            {
                BookId = bookId,
                UserId = userId,
                Rating = rating,
                Comment = comment,
                ReviewDate = DateTime.Now
            };

            _context.Reviews.Add(review);
            _context.SaveChanges();

            return RedirectToAction("Details", new { id = bookId });
        }
    }
}
