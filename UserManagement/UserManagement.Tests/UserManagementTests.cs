using DataAccess.Repositories;
using Services.Dtos;
using Services.Services;
using Utilities;

namespace UserManagement.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_verifies_and_is_salted()
    {
        var a = PasswordHasher.Hash("correct horse");
        var b = PasswordHasher.Hash("correct horse");

        Assert.NotEqual(a, b);
        Assert.DoesNotContain("correct horse", a);
        Assert.True(PasswordHasher.Verify("correct horse", a));
        Assert.False(PasswordHasher.Verify("wrong horse", a));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("plaintext")]
    [InlineData("pbkdf2-sha512.x.y.z")]
    [InlineData("pbkdf2-sha512.1000.not-base64.not-base64")]
    public void Verify_rejects_malformed_hashes(string? stored)
    {
        Assert.False(PasswordHasher.Verify("anything", stored));
    }
}

public class UserServiceTests
{
    private readonly UserRepository _users = new();
    private readonly LoginService _login;
    private readonly MemberService _members;

    public UserServiceTests()
    {
        _login = new LoginService(_users);
        _members = new MemberService(_users);
        Assert.True(_login.CreateAdmin("admin", "Admin#Pass1").Success);
    }

    [Fact]
    public void Admin_can_only_be_created_once_and_requires_strong_password()
    {
        Assert.False(_login.CreateAdmin("root", "Another#1").Success);
        Assert.False(new LoginService(new UserRepository()).CreateAdmin("admin", "short").Success);
    }

    [Fact]
    public void Duplicate_usernames_are_rejected_case_insensitively()
    {
        Assert.True(_members.AddNewMember("alice", "Passw0rd!").Success);
        Assert.False(_members.AddNewMember("ALICE", "Passw0rd!").Success);
        Assert.False(_members.AddNewMember("Admin", "Passw0rd!").Success);
        Assert.Single(_members.GetAllUsernames());
    }

    [Fact]
    public void Passwords_are_stored_hashed_and_login_verifies_them()
    {
        _members.AddNewMember("bob", "Passw0rd!");
        Assert.NotEqual("Passw0rd!", _users.GetByUsername("bob")!.PasswordHash);

        Assert.False(_login.Login(new LoginRequest { Username = "bob", Password = "wrong-pass" }).Success);
        Assert.True(_login.Login(new LoginRequest { Username = "bob", Password = "Passw0rd!" }).Success);
        Assert.Equal(UserType.MEMBER, _login.GetLoginInfo().UserType);
    }

    [Fact]
    public void Disabled_member_cannot_log_in()
    {
        _members.AddNewMember("carol", "Passw0rd!");
        Assert.True(_members.DisableMember("carol").Success);
        Assert.False(_members.DisableMember("admin").Success);

        var response = _login.Login(new LoginRequest { Username = "carol", Password = "Passw0rd!" });
        Assert.False(response.Success);
        Assert.False(_login.GetLoginInfo().IsLoggedIn);
    }

    [Fact]
    public void Change_password_requires_matching_valid_input()
    {
        _members.AddNewMember("dave", "Passw0rd!");

        Assert.False(_members.ChangePassword("dave", "NewPassw0rd", "Different1").Success);
        Assert.False(_members.ChangePassword("dave", "", "").Success);
        Assert.True(_members.ChangePassword("dave", "NewPassw0rd", "NewPassw0rd").Success);

        Assert.False(_login.Login(new LoginRequest { Username = "dave", Password = "Passw0rd!" }).Success);
        Assert.True(_login.Login(new LoginRequest { Username = "dave", Password = "NewPassw0rd" }).Success);
    }
}
