using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;

namespace Project_Display_MVC.Controllers
{
    public class AdminController : Controller
    {
        private readonly DBContextDisplay _context;
        private readonly IWebHostEnvironment _environment;
        public AdminController(DBContextDisplay context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }
        public async Task<IActionResult> Index()
        {
            var taken = await _context.Videos.ToListAsync();    
            return View(taken);
        }

        public async Task<IActionResult> Playlist()
        {
            var playlisten = await _context.Playlists.ToListAsync();
            return View(playlisten);
        }

        public async Task<IActionResult> Goedkeuren(int id) 
        {
            var taak = await _context.Videos.FirstOrDefaultAsync(x => id == x.Id);
            taak.Goedgekeurd = true;
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        public IActionResult CreatePlaylist()
        {
            return View();
        }

        public async Task<IActionResult> CreatePlaylistPost(Playlist playlist)
        {
            var nieuwePlaylist = await _context.Playlists.AddAsync(playlist);
            await _context.SaveChangesAsync();
            return RedirectToAction("Playlist");
        }

        public async Task<IActionResult> DeletePlaylist(int id)
        {
            var playlistGekozen = await _context.Playlists.FindAsync(id);
            _context.Playlists.Remove(playlistGekozen);
            await _context.SaveChangesAsync();

            return RedirectToAction("Playlist");

        }

        public async Task<IActionResult> ViewVideo(int id)
        {
            var video = await _context.Videos.FindAsync(id);

            if(video == null)
            {
                return NotFound();
            }

            return View(video);
        }

        public async Task<IActionResult> StreamVideo(string path)
        {
            path = path.TrimStart('/');

            var fullPath = Path.Combine(_environment.WebRootPath, path);

            if (!System.IO.File.Exists(fullPath))
            {
                return NotFound();
            }
            return PhysicalFile(fullPath, "video/mp4" , enableRangeProcessing: true);
        }

    }
}
