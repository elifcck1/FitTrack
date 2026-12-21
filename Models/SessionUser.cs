namespace FitTrack.Models
{
    public class SessionUser
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public bool IsAdmin { get { return Role == "Admin"; } }
    }
}
