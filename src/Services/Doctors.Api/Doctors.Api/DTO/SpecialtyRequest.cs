using System.ComponentModel.DataAnnotations;

namespace Doctors.Api.DTO;

public class SpecialtyRequest
{
    [Required(ErrorMessage = "Название специальности обязательно.")]
    [MaxLength(100, ErrorMessage = "Название не может быть длиннее 100 символов.")]
    public string Name { get; set; }
}