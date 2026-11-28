using System.ComponentModel.DataAnnotations;

namespace Persistence.Dtos.Auth;

public class RegisterDto
{
    [StringLength(100)]
    [Required(ErrorMessage = "Masukkan nama")]
    public string Name { get; set; } = string.Empty;

    [StringLength(128), EmailAddress]
    [Required(ErrorMessage = "Masukkan emailmu")]
    public string Email { get; set; } = string.Empty;

    [StringLength(256, MinimumLength = 8)]
    [Required(ErrorMessage = "Masukkan kata sandi")]
    public string Password { get; set; } = string.Empty;
}
