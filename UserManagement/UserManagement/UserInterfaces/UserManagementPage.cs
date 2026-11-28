using Services.Services;
using Utilities;

namespace UserManagement.UserInterfaces
{
    public class UserManagementPage
    {
        private readonly LoginService _loginService;
        private readonly AdminPage _adminPage;
        private readonly MemberPage _memberPage;

        public UserManagementPage(LoginService loginService, MemberService memberService)
        {
            _loginService = loginService;
            _adminPage = new AdminPage(loginService, memberService);
            _memberPage = new MemberPage(loginService, memberService);
        }

        public void Start()
        {
            switch (_loginService.GetLoginInfo().UserType)
            {
                case UserType.ADMIN:
                    _adminPage.Start();
                    break;
                case UserType.MEMBER:
                    _memberPage.Start();
                    break;
            }
        }
    }
}
