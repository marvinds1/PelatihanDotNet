using Services.Services;
using Utilities;

namespace UserManagement.UserInterfaces
{
    public class MemberPage
    {
        private static readonly List<string> Options = new()
        {
            "Show Other Account (Member)",
            "Manage Password",
            "Logout"
        };

        private readonly LoginService _loginService;
        private readonly MemberService _memberService;

        public MemberPage(LoginService loginService, MemberService memberService)
        {
            _loginService = loginService;
            _memberService = memberService;
        }

        public void Start()
        {
            var info = _loginService.GetLoginInfo();
            while (info.IsLoggedIn)
            {
                switch (Helpers.GetChoice(Options))
                {
                    case 1:
                        SharedActions.ShowMembers(_memberService);
                        break;
                    case 2:
                        SharedActions.ChangePassword(_memberService, info.Username);
                        break;
                    case 3:
                        _loginService.Logout();
                        Console.WriteLine("You've logged out.");
                        break;
                    default:
                        Console.WriteLine("Invalid option.");
                        break;
                }
            }
        }
    }
}
