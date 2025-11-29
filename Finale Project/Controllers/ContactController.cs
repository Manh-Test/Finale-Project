using Finale_Project.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Finale.Controllers
{
    [Authorize]
    public class ContactController : Controller
    {
        private readonly BookstoreContext _context;

        public ContactController(BookstoreContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {   
            return View();
        }

        [HttpPost]
        public IActionResult Submit(ContactMessage model)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                TempData["Error"] = "You must be logged in to submit a message.";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                model.SubmittedAt = DateTime.Now;
                model.UserId = userId;

                _context.ContactMessages.Add(model);
                _context.SaveChanges();

                TempData["Success"] = "Thank you for your message!";
                return RedirectToAction("Index");
            }

            return View("Index", model);
        }

        public IActionResult Messages(string search)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "admin")
            {
                return RedirectToAction("Login", "Account");
            }

            var messages = _context.ContactMessages
        .Include(m => m.User)
        .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                messages = messages.Where(m =>
                    m.Subject.Contains(search) ||
                    m.User.Username.Contains(search));
            }

            var result = messages
                .OrderByDescending(m => m.SubmittedAt)
                .ToList();

            return View(result);
        }
    }
}
