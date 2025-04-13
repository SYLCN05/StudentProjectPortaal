using Microsoft.EntityFrameworkCore;
using Project_Display_MVC.Models;

namespace Project_Display_MVC.Data
{
    public class DBContextDisplay:DbContext
    {
        public DBContextDisplay(DbContextOptions<DBContextDisplay> options):base(options) 
        {
            
        }
        public DbSet<Student> Studenten {  get; set; }
        public DbSet<Video> Videos { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<PlaylistVideos> PlaylistVideos { get; set; }

    }
}
