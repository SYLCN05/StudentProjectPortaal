using System.Text.Json.Serialization;

namespace Project_Display_MVC.Models
{
    public class Playlist
    {
        public int Id { get; set; }
        public string Naam { get; set; }
        public DateTime DatumAanmaak { get; set; } = DateTime.UtcNow;
        [JsonIgnore]
        public List<PlaylistVideos> PlaylistVideos { get; set; }
    }
}
