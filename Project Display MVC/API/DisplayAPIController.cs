using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;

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
    }
}
