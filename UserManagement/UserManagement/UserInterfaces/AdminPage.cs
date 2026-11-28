using Services.Services;
using Utilities;

namespace UserManagement.UserInterfaces
{
    public class AdminPage
    {
        private static readonly List<string> Options = new()
        {
            "Add member account",
            "Disable member account",
            "Show Other Account (Member)",
            "Manage Password",
            "Logout"
        };

        private readonly LoginService _loginService;
        private readonly MemberService _memberService;

        public AdminPage(LoginService loginService, MemberService memberService)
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
                        Console.WriteLine("Enter member username:");
                        var username = Console.ReadLine() ?? string.Empty;
                        var password = Helpers.ReadSecret("Enter member password:");
                        SharedActions.Report(_memberService.AddNewMember(username, password), "Member added.");
                        break;
                    case 2:
                        Console.WriteLine("Enter member username:");
                        SharedActions.Report(_memberService.DisableMember(Console.ReadLine() ?? string.Empty), "Member disabled.");
                        break;
                    case 3:
                        SharedActions.ShowMembers(_memberService);
                        break;
                    case 4:
                        SharedActions.ChangePassword(_memberService, info.Username);
                        break;
                    case 5:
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
