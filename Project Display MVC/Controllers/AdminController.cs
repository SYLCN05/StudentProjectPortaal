using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_Display_MVC.Data;

namespace Project_Display_MVC.Controllers
{
    public class AdminController : Controller
    {
        private readonly DBContextDisplay _context;

        public AdminController(DBContextDisplay context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            var taken = await _context.Videos.ToListAsync();    
            return View(taken);
        }

        public IActionResult Playlist()
        {
            return View();
        }

        public async Task<IActionResult> Goedkeuren(int id) 
        {
            var taak = await _context.Videos.FirstOrDefaultAsync(x => id == x.Id);
            taak.Goedgekeurd = true;
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

    }
}
