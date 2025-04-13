namespace Project_Display_MVC.Models
{
    public class Student
    {
        public int Id { get; set; }
        public string Email { get; set; }
       
        public List<Video>? Videos { get; set; }
    }
}
