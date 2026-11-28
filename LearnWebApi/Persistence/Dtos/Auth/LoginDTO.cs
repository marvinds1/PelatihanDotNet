using System.ComponentModel.DataAnnotations;

namespace Persistence.Dtos.Auth;

public class LoginDTO
{
    [Required(ErrorMessage = "Masukkan emailmu"), StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Masukkan kata sandi"), StringLength(256)]
    public string Password { get; set; } = string.Empty;
}
