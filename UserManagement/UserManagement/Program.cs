using DataAccess.Repositories;
using Services.Services;
using UserManagement.UserInterfaces;
using Utilities;

namespace UserManagement
{
    internal class Program
    {
        private const string AdminUserEnv = "USERMANAGEMENT_ADMIN_USERNAME";
        private const string AdminPasswordEnv = "USERMANAGEMENT_ADMIN_PASSWORD";

        static void Main(string[] args)
        {
            var users = new UserRepository();
            var loginService = new LoginService(users);
            var memberService = new MemberService(users);

            var adminUser = Environment.GetEnvironmentVariable(AdminUserEnv) is { Length: > 0 } u ? u : "admin";
            while (!loginService.HasAdmin)
            {
                var password = Environment.GetEnvironmentVariable(AdminPasswordEnv);
                if (string.IsNullOrEmpty(password))
                {
                    Console.WriteLine($"First run: set a password for admin account '{adminUser}'.");
                    password = Helpers.ReadSecret("Admin password:");
                }

                var result = loginService.CreateAdmin(adminUser, password);
                if (!result.Success)
                {
                    Console.WriteLine(result.Error);
                    if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(AdminPasswordEnv)))
                        return;
                }
            }

            var loginPage = new LoginPage(loginService);
            var managementPage = new UserManagementPage(loginService, memberService);
            while (true)
            {
                loginPage.Start();
                managementPage.Start();
            }
        }
    }
}
