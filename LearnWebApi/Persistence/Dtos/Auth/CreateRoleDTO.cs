using System.ComponentModel.DataAnnotations;

namespace Persistence.Dtos.Auth;

public class CreateRoleDTO
{
    [Required(ErrorMessage = "Masukkan nama role"), StringLength(256)]
    public string RoleName { get; set; } = string.Empty;
}
