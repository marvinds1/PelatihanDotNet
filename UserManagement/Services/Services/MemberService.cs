using DataAccess.Models;
using DataAccess.Repositories;
using Services.Dtos;
using Utilities;

namespace Services.Services
{
    public class MemberService
    {
        private readonly UserRepository _users;

        public MemberService(UserRepository users)
        {
            _users = users;
        }

        public OperationResult AddNewMember(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username)) return OperationResult.Fail("Username is required.");
            if (PasswordPolicy.Validate(password) is { } error) return OperationResult.Fail(error);

            var member = new Member { Username = username.Trim(), PasswordHash = PasswordHasher.Hash(password) };
            return _users.TryAdd(member) ? OperationResult.Ok() : OperationResult.Fail("Username is already taken.");
        }

        public OperationResult DisableMember(string username)
        {
            if (_users.GetByUsername(username) is not Member member)
                return OperationResult.Fail("Member not found.");

            member.IsDisabled = true;
            return OperationResult.Ok();
        }

        public IReadOnlyList<string> GetAllUsernames() =>
            _users.GetAll().OfType<Member>().Select(m => m.Username).ToList();

        public OperationResult ChangePassword(string username, string newPassword, string confirmation)
        {
            if (newPassword != confirmation) return OperationResult.Fail("Passwords do not match.");
            if (PasswordPolicy.Validate(newPassword) is { } error) return OperationResult.Fail(error);

            var user = _users.GetByUsername(username);
            if (user is null) return OperationResult.Fail("User not found.");

            user.PasswordHash = PasswordHasher.Hash(newPassword);
            return OperationResult.Ok();
        }
    }
}
