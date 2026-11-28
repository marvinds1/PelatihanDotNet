using Services.Dtos;
using Services.Services;
using Utilities;

namespace UserManagement.UserInterfaces
{
    internal static class SharedActions
    {
        public static void ShowMembers(MemberService members)
        {
            Console.WriteLine();
            Console.WriteLine("List Account:");
            foreach (var username in members.GetAllUsernames())
                Console.WriteLine(username);
        }

        public static void ChangePassword(MemberService members, string username)
        {
            var first = Helpers.ReadSecret("Enter the new password:");
            var second = Helpers.ReadSecret("Repeat the new password:");
            Report(members.ChangePassword(username, first, second), "Password updated.");
        }

        public static void Report(OperationResult result, string successMessage) =>
            Console.WriteLine(result.Success ? successMessage : result.Error);
    }
}
