using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;
using Microsoft.AspNetCore.Authorization;


namespace Project_Display_MVC.Controllers
{
    //[Authorize(Roles = "Admin")]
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


        public async Task<IActionResult> Afkeuren(int id)
        {
            var afgekeurdeTaak = await _context.Videos.FirstOrDefaultAsync(t => id == t.Id);
            afgekeurdeTaak.Goedgekeurd = false;
            await _context.SaveChangesAsync();
            return RedirectToAction("GoedgekeurdeVideos");
        }

        public async Task<IActionResult> GoedgekeurdeVideos(int id)
        {
            var videos = await _context.Videos.ToListAsync();
            return View(videos);
                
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

        public async Task<IActionResult> ViewPlaylist(int id)
        {
            var playlist = await _context.Playlists
                .Include(p => p.PlaylistVideos)
                .ThenInclude(pv => pv.Video)
                .FirstOrDefaultAsync(p => p.Id == id);

            if(playlist == null)
            {
                return NotFound();
            }
            return View(playlist);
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

        

        public IActionResult CombinePlaylistsAndVideos()
        {
            var viewModel = new CombinePlaylistAndVideosViewModel
            {
                Playlisen = _context.Playlists.ToList(),
                AlleVideos = _context.Videos.ToList(),
                GeselecteerdeVideoIds = new List<int>() 
            };
            return View(viewModel);
        }

        [HttpPost]  
        public IActionResult CombinePlaylistsAndVideos(CombinePlaylistAndVideosViewModel model)
        {

            if (model.GeselecteerdeVideoIds != null)
            {
                foreach (var videoId in model.GeselecteerdeVideoIds)
                {
                    // Checken of de combinatie al bestaat in de tabel
                    bool bestaatAl = _context.PlaylistVideos
                        .Any(pv => pv.PlaylistId == model.PlaylistId && pv.VideoId == videoId);

                    if (!bestaatAl)
                    {
                        _context.PlaylistVideos.Add(new PlaylistVideos
                        {
                            PlaylistId = model.PlaylistId,
                            VideoId = videoId
                        });
                        
                    }
                    else
                    {
                        return BadRequest();
                    }
                }

                _context.SaveChanges();
            }
            else
            {
                return BadRequest();
            }

            return RedirectToAction("CombinePlaylistsAndVideos"); 

        }
    }
}
