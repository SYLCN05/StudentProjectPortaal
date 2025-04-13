using Microsoft.AspNetCore.Mvc;

namespace Project_Display_MVC.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Playlist()
        {
            return View();
        }

    }
}
