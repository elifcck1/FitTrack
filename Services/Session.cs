using FitTrack.Models;

namespace FitTrack.Services
{
    public static class Session
    {
        public static SessionUser CurrentUser { get; private set; }
        public static bool IsLoggedIn { get { return CurrentUser != null; } }
        public static bool IsAdmin { get { return CurrentUser != null && CurrentUser.IsAdmin; } }
        public static bool LogoutRequested { get; private set; }

        public static void Start(SessionUser user) { CurrentUser = user; LogoutRequested = false; }
        public static void Logout() { CurrentUser = null; LogoutRequested = true; }
        public static void Clear() { CurrentUser = null; LogoutRequested = false; }
    }
}