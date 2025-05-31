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
                TempData["SuccessMessage"] = "Je video is succesvol ge�pload en wacht op goedkeuring.";
                TempData["MessageType"] = "success";
                return View();
            }

            TempData["ErrorMessage"] = errorMessage;
            TempData["MessageType"] = "danger";
            return View();
        }

  // Verstuurt de magic link naar het opgegeven email adres
        [HttpPost]
        public async Task<IActionResult> SendMagicLink(string email)
        {
            try
            {
                // Geneereer een token op basis van email adres
                var token = _magicLinkService.GenerateToken(email);

                // Stelt een callback url in die de token bevat
                var callbackUrl = Url.Action("VerifyToken", "Home", new { token = token }, Request.Scheme); 

                // Verstuurt de link via e-mail
                await _magicLinkService.SendMagicLinkAsync(email, callbackUrl);

                // toont de linkverzonden view
                return View("LinkVerzonden");
            }
            catch (ApplicationException ex)
            {
                // Foutmelding in het inlog scherm
                ModelState.AddModelError(string.Empty, ex.InnerException?.Message ?? ex.Message);
                return View("Login");
            }
        }

        // Verifieer de token en logt de gebruiker in
        public IActionResult VerifyToken(string token)
        {
            // poging tot validatie
            var principal = _magicLinkService.ValidateToken(token);
            if (principal == null) return Unauthorized();

            // Plaats token in een cookie voor authenticatie
            Response.Cookies.Append("auth_token", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = false, // true bij https
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddMinutes(15)
            });

            return RedirectToAction("Index"); // terug naar hoofdpagina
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
