namespace Project_Display_MVC.Models
{
    public class CombinePlaylistAndVideosViewModel
    {
        public int PlaylistId { get; set; }
        public List<Playlist> Playlisen { get; set; }

        public List<int> GeselecteerdeVideoIds { get; set; }
        public List<Video> AlleVideos { get; set; }
      


    }
}
