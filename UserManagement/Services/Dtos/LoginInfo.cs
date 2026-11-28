using Utilities;

namespace Services.Dtos
{
    public class LoginInfo
    {
        public bool IsLoggedIn { get; set; }
        public string Username { get; set; } = string.Empty;
        public UserType? UserType { get; set; }
    }
}
