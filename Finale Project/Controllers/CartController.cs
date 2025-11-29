using Finale_Project.Models;
using Finale_Project.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace Finale_Project.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly BookstoreContext _context;

        public CartController(BookstoreContext context)
        {
            _context = context;
        }
        public class CartItemDto
        {
            public int BookId { get; set; }
            public int Quantity { get; set; }
        }

        public IActionResult Index()
        {
            var username = User.Identity?.Name;
            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var cartItems = _context.Carts
                .Where(c => c.UserId == user.Id)
                .Include(c => c.Book)
                .ToList();

            return View(cartItems);
        }

        [HttpPost]
        public IActionResult Add(CartItemDto dto)
        {
            if (!User.Identity.IsAuthenticated)
                return Unauthorized(); 

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var existingCart = _context.Carts
                .FirstOrDefault(c => c.UserId == userId && c.BookId == dto.BookId);

            if (existingCart != null)
            {
                existingCart.Quantity += dto.Quantity;
            }
            else
            {
                _context.Carts.Add(new Cart
                {
                    UserId = userId,
                    BookId = dto.BookId,
                    Quantity = dto.Quantity
                });
            }

            _context.SaveChanges();
            return Ok();
        }


        [HttpPost]
        public IActionResult RemoveFromCart(int id)
        {
            var item = _context.Carts.FirstOrDefault(c => c.Id == id);
            if (item != null)
            {
                _context.Carts.Remove(item);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }
        [HttpGet]
        public IActionResult Checkout()
        {
            var username = User.Identity?.Name;
            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var cartItems = _context.Carts
                .Include(c => c.Book)
                .Where(c => c.UserId == user.Id)
                .ToList();

            return View(cartItems);
        }

        [HttpPost]
        public IActionResult CheckoutConfirm()
        {
            var username = User.Identity?.Name;
            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var cartItems = _context.Carts
                .Include(c => c.Book)
                .Where(c => c.UserId == user.Id)
                .ToList();

            if (!cartItems.Any())
                return RedirectToAction("Index", "Cart");

            decimal totalCost = 0;

            foreach (var item in cartItems)
            {
                if (item.Book == null || item.Book.Stock < item.Quantity)
                {
                    ModelState.AddModelError("", $"Insufficient stock for {item.Book?.Title ?? "a book"}.");
                    return View("Checkout", cartItems);
                }

                var transaction = new Transaction
                {
                    AccountId = user.Id,
                    BookId = item.BookId.Value,
                    Quantity = item.Quantity,
                    TotalAmount = item.Book.Price.Value * item.Quantity,
                    TransactionDate = DateTime.Now,
                    Source = "Cart Checkout"
                };
                totalCost += transaction.TotalAmount;

                item.Book.Stock -= item.Quantity;

                if (item.Book.Stock <= 0)
                {
                    item.Book.OnSale = false;
                }

                _context.Transactions.Add(transaction);
            }

            if (user.Balance < totalCost)
            {
                ModelState.AddModelError("", "Insufficient balance.");
                return View("Checkout", cartItems);
            }


            user.Balance -= totalCost;

            _context.Carts.RemoveRange(cartItems);
            _context.SaveChanges();

            return RedirectToAction("ThankYou");
        }

        [HttpGet("Cart/BuyNow/{id}")]
        public IActionResult BuyNow(int id)
        {
            var book = _context.Books.Find(id);
            if (book == null)
                return NotFound();

            var viewModel = new BuyNowViewModel
            {
                Book = book,
                Quantity = 1
            };

            return View("BuyNow", viewModel);
        }

        [HttpPost]
        public IActionResult BuyNowConfirm(int bookId, int quantity = 1)
        {
            var username = User.Identity?.Name;
            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var book = _context.Books.FirstOrDefault(b => b.Id == bookId);
            if (book == null || book.Stock < quantity)
            {
                ModelState.AddModelError("", "This book is not available or stock is insufficient.");
                var vm = new BuyNowViewModel
                {
                    Book = book,
                    Quantity = quantity
                };
                return View("BuyNow", vm); 
            }

            if (user.Balance < book.Price * quantity)
            {
                ModelState.AddModelError("", "Insufficient balance.");
                var vm = new BuyNowViewModel
                {
                    Book = book,
                    Quantity = quantity
                };
                return View("BuyNow", vm);
            }

            var transaction = new Transaction
            {
                AccountId = user.Id,
                BookId = book.Id,
                Quantity = quantity,
                TotalAmount = book.Price.Value * quantity,
                TransactionDate = DateTime.Now,
                Source = "Buy Now"
            };

            book.Stock -= quantity;
            if (book.Stock <= 0)
            {
                book.OnSale = false;
            }

            user.Balance -= book.Price.Value * quantity;

            _context.Transactions.Add(transaction);
            _context.SaveChanges();

            return RedirectToAction("ThankYou");
        }


        public IActionResult ThankYou()
        {
            return View();
        }

        public IActionResult History(string search)
        {
            var username = User.Identity?.Name;
            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var transactions = _context.Transactions
                .Include(t => t.Book)
                .Where(t => t.AccountId == user.Id)
                .AsEnumerable()
                .GroupBy(t => t.TransactionDate.Date)
                .Select(group => new
                {
                    Date = group.Key,
                    Total = group.Sum(x => x.TotalAmount),
                    Items = group
                        .GroupBy(x => x.BookId)
                        .Select(g => new
                        {
                            Book = g.First().Book,
                            Quantity = g.Sum(x => x.Quantity),
                            TotalAmount = g.Sum(x => x.TotalAmount)
                        }).ToList()
                }).ToList();

            if (!string.IsNullOrEmpty(search))
            {
                transactions = transactions
                    .Where(t => t.Date.ToString("d").Contains(search))
                    .ToList();
            }

            ViewBag.Summary = transactions;
            return View();
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int id, int quantity)
        {
            if (quantity < 1)
                return RedirectToAction("Index");

            var cartItem = _context.Carts.Include(c => c.Book).FirstOrDefault(c => c.Id == id);
            if (cartItem == null)
                return RedirectToAction("Index");

            if (cartItem.Book != null && quantity > cartItem.Book.Stock)
            {
                TempData["Error"] = $"Only {cartItem.Book.Stock} left in stock for {cartItem.Book.Title}.";
                return RedirectToAction("Index");
            }

            cartItem.Quantity = quantity;
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult UpdateQuantityAjax(int id, int quantity)
        {
            if (quantity < 1)
                return BadRequest(new { success = false, message = "Quantity must be at least 1." });

            var cartItem = _context.Carts.Include(c => c.Book).FirstOrDefault(c => c.Id == id);
            if (cartItem == null)
                return NotFound(new { success = false, message = "Item not found." });

            if (cartItem.Book != null && quantity > cartItem.Book.Stock)
            {
                return BadRequest(new { success = false, message = $"Only {cartItem.Book.Stock} left in stock for {cartItem.Book.Title}." });
            }

            cartItem.Quantity = quantity;
            _context.SaveChanges();

            var subtotal = cartItem.Book?.Price * cartItem.Quantity ?? 0;
            var total = _context.Carts
                .Include(c => c.Book)
                .Where(c => c.UserId == cartItem.UserId)
                .Sum(c => (c.Book!.Price ?? 0) * c.Quantity);

            return Json(new
            {
                success = true,
                subtotal = subtotal,
                total = total
            });
        }

    }
}
