using System.ComponentModel.DataAnnotations;
using Doctors.Api.Data;

namespace Doctors.Api.DTO;

public class DoctorRequest
{
    [Required(ErrorMessage = "Фамилия обязательна.")]
    [MaxLength(100, ErrorMessage = "Фамилия не может быть длиннее 100 символов.")]
    public string LastName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Имя обязательно.")]
    [MaxLength(100, ErrorMessage = "Имя не может быть длиннее 100 символов.")]
    public string FirstName { get; set; } = string.Empty;
    
    [MaxLength(100, ErrorMessage = "Отчество не может быть длиннее 100 символов.")]
    public string? MiddleName { get; set; }
    
    [Required(ErrorMessage = "Специальность обязательна.")]
    public Guid? SpecialtyId { get; set; }
    
    [MaxLength(20, ErrorMessage = "Кабинет не может быть длиннее 20 символов.")]
    public string? Cabinet { get; set; }
    
    
}