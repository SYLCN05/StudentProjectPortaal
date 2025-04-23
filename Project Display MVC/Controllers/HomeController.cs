// Controllers/HomeController.cs
using Microsoft.AspNetCore.Mvc;
using Project_Display_MVC.Models;
using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Project_Display_MVC.Data;
using Project_Display_MVC.Services;
using System.Threading.Tasks;

namespace Project_Display_MVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly VideoService _videoService;

        public HomeController(ILogger<HomeController> logger, VideoService videoService)
        {
            _logger = logger;
            _videoService = videoService;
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

        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile videoFile, string title, string beschrijving, int studentId)
        {
            var (success, errorMessage, _) = await _videoService.UploadVideoAsync(videoFile, title, beschrijving, studentId);

            if (!success)
            {
                ModelState.AddModelError("", errorMessage);
                return View();
            }

            return RedirectToAction("Index");
        }
    }
}