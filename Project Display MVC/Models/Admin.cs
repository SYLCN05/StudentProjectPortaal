namespace Project_Display_MVC.Models
{
    public class Admin
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string Wachtwoord {  get; set; }

        public List<Video> Videos { get; set; }
    }
}
