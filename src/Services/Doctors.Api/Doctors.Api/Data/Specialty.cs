using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Doctors.Api.Data;

[Table("specialty")]
[Index(nameof(Name), IsUnique = true, Name = "ux_specialty_name")]
public class Specialty
{
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Column("name", TypeName = "varchar(100)")]
    public string Name { get; set; } = string.Empty;
}