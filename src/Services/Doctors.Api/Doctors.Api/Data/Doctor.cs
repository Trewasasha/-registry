using System.ComponentModel.DataAnnotations.Schema;

namespace Doctors.Api.Data;

[Table("doctor")]
public class Doctor
{
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Column("last_name", TypeName = "varchar(100)")]
    public string LastName { get; set; } = string.Empty;
    
    [Column("first_name", TypeName = "varchar(100)")]
    public string FirstName { get; set; } = string.Empty;
    
    [Column("middle_name", TypeName = "varchar(100)")]
    public string? MiddleName { get; set; }
    
    [Column("specialty_id")]
    public Guid SpecialtyId { get; set; }

    [ForeignKey(nameof(SpecialtyId))] 
    public Specialty Specialty { get; set; } = null!;
    
    [Column("cabinet", TypeName = "varchar(20)")]
    public string? Cabinet { get; set; }
    
    [Column("status")]
    public DoctorStatus Status { get; set; }
}