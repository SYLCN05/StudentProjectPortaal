using Microsoft.AspNetCore.Mvc;
using Project_Display_MVC.Models;
using System.Diagnostics;

namespace Project_Display_MVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Login()
        {
            return View();
        }

        public IActionResult Upload()
        {
            return View();
        }

        

    }
}
