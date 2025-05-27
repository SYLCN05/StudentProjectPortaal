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
        private readonly VideoService _videoService;
        public HomeController(ILogger<HomeController> logger, IMagicLinkService magicLinkService, IWebHostEnvironment environment, DBContextDisplay context, VideoService videoService)
        {
            _logger = logger;
            _magicLinkService = magicLinkService;
            _environment = environment;
            _context = context;
            _videoService = videoService;
        }

        public async Task<IActionResult> Index()
        {
            var randomVideos = await _context.Videos
                .Include(v => v.Student)
                .Where(v => v.Goedgekeurd)
                .OrderBy(x => Guid.NewGuid())
                .Take(3)
                .ToListAsync();
            return View(randomVideos);
        }

        public IActionResult Login()
        {
            return View();
        }

        //[Authorize(Roles = "Admin,Student")]
        public IActionResult Upload()
        {
            return View();
        }

        [Route("AccesDenied")]
        public IActionResult AccesDenied()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile videoFile, string title, string beschrijving, int studentId)
        {
            var (success, errorMessage, video) = await _videoService.UploadVideoAsync(videoFile, title, beschrijving, studentId);

            if (success)
            {
                TempData["SuccessMessage"] = "Je video is succesvol geüpload en wacht op goedkeuring.";
                TempData["MessageType"] = "success";
                return View();
            }

            TempData["ErrorMessage"] = errorMessage;
            TempData["MessageType"] = "danger";
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendMagicLink(string email)
        {
            try
            {
                var token = _magicLinkService.GenerateToken(email);
                var callbackUrl = Url.Action("VerifyToken", "Home", new { token = token }, Request.Scheme);

                await _magicLinkService.SendMagicLinkAsync(email, callbackUrl);

                return View("LinkVerzonden");
            }
            catch (ApplicationException ex)
            {
                // Voeg foutmelding toe aan het model zodat het zichtbaar is in de view
                ModelState.AddModelError(string.Empty, ex.InnerException?.Message ?? ex.Message);
                return View("Login");
            }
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

        //ZoekBalk functionaliteit in de VideosOverzicht pagina (Geen aparte Service van gemaakt nog omdat het te minimaal/klein is in functionaliteit)
        [HttpGet]
        public async Task<IActionResult> SearchVideos(string search)
        {
            var query = _context.Videos
                .Include(v => v.Student)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(v => v.Title.ToLower().Contains(search.ToLower()));
                ViewData["SearchTerm"] = search;
            }

            var videos = await query.ToListAsync();
            return View("VideosOverzicht", videos);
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

        public async Task<IActionResult> BekijkenVideoAfspelen(string path)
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
