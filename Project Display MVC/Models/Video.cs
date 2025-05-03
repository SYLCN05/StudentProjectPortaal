using System.Text.Json.Serialization;

namespace Project_Display_MVC.Models
{
    public class Video
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Beschrijving { get; set; }

        public bool Goedgekeurd { get; set; }

        public DateTime UploadDatum { get; set; } 

        public int StudentId { get; set; }

        public Student Student { get; set; }

        public string VideoPad { get; set; }
        [JsonIgnore]
        public List<PlaylistVideos> PlaylistVideos { get; set; }
    }
}
