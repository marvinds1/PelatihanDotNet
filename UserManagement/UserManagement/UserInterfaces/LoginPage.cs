using Services.Dtos;
using Services.Services;
using Utilities;

namespace UserManagement.UserInterfaces
{
    public class LoginPage
    {
        private readonly LoginService _loginService;

        public LoginPage(LoginService loginService)
        {
            _loginService = loginService;
        }

        public void Start()
        {
            Console.WriteLine("Enter username");
            var username = Console.ReadLine() ?? string.Empty;
            var password = Helpers.ReadSecret("Enter password");

            var response = _loginService.Login(new LoginRequest { Username = username, Password = password });
            var info = _loginService.GetLoginInfo();

            Console.WriteLine("==================================================");
            Console.WriteLine(info.IsLoggedIn
                ? $"Welcome, {info.Username}. You're logged in as {info.UserType}"
                : response.Error);
            Console.WriteLine("==================================================");
        }
    }
}
