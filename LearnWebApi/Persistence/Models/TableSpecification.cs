using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Persistence.Models;

[Table("TableSpecification")]
public class TableSpecification
{
    [Key]
    public Guid TableId { get; set; }

    public int TableNumber { get; set; }

    public int ChairNumber { get; set; }

    [Required, MaxLength(75)]
    public string TablePic { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? TableType { get; set; }
}
