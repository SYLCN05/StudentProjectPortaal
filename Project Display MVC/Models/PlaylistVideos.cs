using System.Text.Json.Serialization;

namespace Project_Display_MVC.Models
{
    public class PlaylistVideos
    {
        public int PlaylistId { get; set; }
        [JsonIgnore]
        public Playlist Playlist { get; set; }

        public int VideoId { get; set; }
        public Video Video { get; set; }

        public int Volgorde {  get; set; }
    }
}
