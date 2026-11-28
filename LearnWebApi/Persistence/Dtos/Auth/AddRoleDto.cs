using System.ComponentModel.DataAnnotations;

namespace Persistence.Dtos.Auth;

public class AddRoleToUserDto
{
    [Required(ErrorMessage = "Masukkan ID pengguna")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Masukkan Role"), StringLength(256)]
    public string Role { get; set; } = string.Empty;
}
