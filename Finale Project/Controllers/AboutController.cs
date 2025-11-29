using Microsoft.AspNetCore.Mvc;

namespace Finale.Controllers
{
    public class AboutController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
