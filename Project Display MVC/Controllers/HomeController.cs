using Microsoft.AspNetCore.Mvc;
using Project_Display_MVC.Models;
using Project_Display_MVC.Services;
using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;


namespace Project_Display_MVC.Controllers
{

    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IMagicLinkService _magicLinkService;

        public HomeController(ILogger<HomeController> logger, IMagicLinkService magicLinkService)
        {
            _logger = logger;
            _magicLinkService = magicLinkService;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Login()
        {
            return View();
        }

        [Authorize(Roles = "Admin,Student")]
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
        public async Task<IActionResult> SendMagicLink(string email)
        {
            try
            {
                Console.WriteLine("Link is verstuurd");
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

    }
}
