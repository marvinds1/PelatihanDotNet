using DataAccess.Models;
using DataAccess.Repositories;
using Services.Dtos;
using Utilities;

namespace Services.Services
{
    public class LoginService
    {
        private readonly UserRepository _users;
        private readonly LoginInfo _loginInfo = new();

        public LoginService(UserRepository users)
        {
            _users = users;
        }

        public bool HasAdmin => _users.GetAll().OfType<Admin>().Any();

        public OperationResult CreateAdmin(string username, string password)
        {
            if (HasAdmin) return OperationResult.Fail("An admin account already exists.");
            if (string.IsNullOrWhiteSpace(username)) return OperationResult.Fail("Username is required.");
            if (PasswordPolicy.Validate(password) is { } error) return OperationResult.Fail(error);

            var admin = new Admin { Username = username.Trim(), PasswordHash = PasswordHasher.Hash(password) };
            return _users.TryAdd(admin) ? OperationResult.Ok() : OperationResult.Fail("Username is already taken.");
        }

        public LoginResponse Login(LoginRequest request)
        {
            var user = _users.GetByUsername(request.Username);
            if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
                return new LoginResponse { Success = false, Error = "Wrong username or password." };

            if (user is Member { IsDisabled: true })
                return new LoginResponse { Success = false, Error = "Your account has been disabled!" };

            _loginInfo.Username = user.Username;
            _loginInfo.IsLoggedIn = true;
            _loginInfo.UserType = user is Admin ? UserType.ADMIN : UserType.MEMBER;

            return new LoginResponse { Success = true };
        }

        public void Logout()
        {
            _loginInfo.IsLoggedIn = false;
            _loginInfo.Username = string.Empty;
            _loginInfo.UserType = null;
        }

        public LoginInfo GetLoginInfo() => _loginInfo;
    }
}
