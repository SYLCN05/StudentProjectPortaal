using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;
using System.IO.Compression;

namespace Project_Display_MVC.API
{
    [Route("api/display")]
    [ApiController]
    public class DisplayAPIController : ControllerBase
    {
        private readonly DBContextDisplay _context;
        public DisplayAPIController(DBContextDisplay context)
        {
            _context = context;
        }

        [HttpGet("GetPlaylistVideos")]
        public async Task<ActionResult> GetPlaylistvideos()
        {
            var playlistVideos = await _context.PlaylistVideos
                .Include(pv => pv.Video)
                .ToListAsync();

            return Ok(playlistVideos);
              
        }

        [HttpGet("{playlistId}")]
        public async Task<IActionResult> DownloadPlaylistVideos(int playlistId)
        {
            var playlistVideos = await _context.PlaylistVideos
                .Include(pv => pv.Video)
                .Where(pv => pv.PlaylistId == playlistId)
                .OrderBy(pv => pv.Volgorde)
                .ToListAsync();

            if (playlistVideos == null || !playlistVideos.Any())
            {
                return NotFound("Playlist bevat geen video's of bestaat niet.");
            }

            using (var memoryStream = new MemoryStream())
            {
                using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                {
                    foreach (var pv in playlistVideos)
                    {
                        var bestandNaam = pv.Video.VideoPad.TrimStart('/'); 
                        var webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                        var fullPath = Path.Combine(webRootPath, bestandNaam.Replace("/", Path.DirectorySeparatorChar.ToString()));


                        if (System.IO.File.Exists(fullPath))
                        {
                            var fileName = Path.GetFileName(fullPath); 
                            var videoBytes = await System.IO.File.ReadAllBytesAsync(fullPath);
                            var entry = archive.CreateEntry(fileName, CompressionLevel.Fastest);

                            using (var entryStream = entry.Open())
                            using (var videoStream = new MemoryStream(videoBytes))
                            {
                                await videoStream.CopyToAsync(entryStream);
                            }

                         
                        }
                       
                    }

                }

                return File(memoryStream.ToArray(), "application/zip", $"playlist_{playlistId}.zip");
            }
        }
    }
}
