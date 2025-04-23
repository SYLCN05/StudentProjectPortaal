namespace Project_Display_MVC.Models
{
    public class Playlist
    {
        public int Id { get; set; }
        public string Naam { get; set; }
        public DateTime DatumAanmaak { get; set; } = DateTime.UtcNow;
        public List<PlaylistVideos> PlaylistVideos { get; set; }
    }
}
