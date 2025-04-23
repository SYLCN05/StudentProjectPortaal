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

        public DbSet<Playlist> Playlists { get; set; }
        public DbSet<PlaylistVideos> PlaylistVideos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Student>().HasData(
                new Student { Id = 1, Email = "S1195133@student.windesheim.nl",},
                new Student { Id=2, Email= "S1182823@student.windesheim.nl"},
                new Student { Id=3, Email= "S1193847@student.windesheim.nl"}
                );
            modelBuilder.Entity<Video>().HasData(
                new Video { Id=1, Title= "TestVideo1", Beschrijving= "Dit is een beschrijving", Goedgekeurd=false, UploadDatum = new DateTime(2025, 4, 12, 13, 30, 0, DateTimeKind.Utc), VideoPad="/videos/Testvideo1.mp4", StudentId=1},
                 new Video{ Id =2, Title = "TestVideo2", Beschrijving = "Dit is ook een beschrijving", Goedgekeurd = false, UploadDatum = new DateTime(2025, 4, 14, 12, 30, 0, DateTimeKind.Utc), VideoPad = "/videos/Testvideo2.mp4", StudentId=2}
                );

            modelBuilder.Entity<PlaylistVideos>()
                .HasKey(pv => new { pv.PlaylistId, pv.VideoId });
        }

        

    }
}
