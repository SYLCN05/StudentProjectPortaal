using Microsoft.AspNetCore.Mvc;
using Project_Display_MVC.Models;
using Project_Display_MVC.Services;
using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Project_Display_MVC.Data;
using Microsoft.EntityFrameworkCore;


namespace Project_Display_MVC.Controllers
{

    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IMagicLinkService _magicLinkService;
        private readonly IWebHostEnvironment _environment;
        private readonly DBContextDisplay _context;
        public HomeController(ILogger<HomeController> logger, IMagicLinkService magicLinkService, IWebHostEnvironment environment, DBContextDisplay context)
        {
            _logger = logger;
            _magicLinkService = magicLinkService;
            _environment = environment;
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Login()
        {
            return View();
        }

        // [Authorize] werkt nog niet
        public IActionResult Upload()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendMagicLink(string email)
        {
            Console.WriteLine("Link is verstuurd");
            var token = _magicLinkService.GenerateToken(email);
            var callbackUrl = Url.Action("VerifyToken", "Home", new { token = token }, Request.Scheme);

            await _magicLinkService.SendMagicLinkAsync(email, callbackUrl);

            return View("LinkVerzonden");
        }

        public IActionResult VerifyToken(string token)
        {
            var principal = _magicLinkService.ValidateToken(token);
            if (principal == null) return Unauthorized();

            var email = principal.FindFirst(ClaimTypes.Email)?.Value;

            Response.Cookies.Append("auth_token", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = false, // alleen true als je HTTPS gebruikt
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddMinutes(15)
            });

            return RedirectToAction("Index"); 
        }

        
        public async Task<IActionResult> VideosOverzicht()
        {
            var videos = await _context.Videos
                .Include(v => v.Student)
                .ToListAsync();
            return View(videos);
        }

        public async Task<IActionResult> BekijkenVideo(int id)
        {
            var video = await _context.Videos
                .Include(v => v.Student)
                .FirstOrDefaultAsync(v => v.Id == id);

            if(video == null)
            {
                return NotFound();
            }

            return View(video);
        }

        public async Task<IActionResult> StreamVideo(string path)
        {
            path = path.TrimStart('/');

            var fullpath = Path.Combine(_environment.WebRootPath, path);

            if (!System.IO.File.Exists(fullpath))
            {
                return NotFound();
            }

            return PhysicalFile(fullpath, "video/mp4", enableRangeProcessing: true);
        }
    }
}
