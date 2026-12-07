using System.ComponentModel.DataAnnotations;
using Doctors.Api.Data;

namespace Doctors.Api.DTO;

public class DoctorSearchParams
{
    [MaxLength(100, ErrorMessage = "Фамилия врача не должна превышать 100 символов.")]
    public string? LastName { get; set; }
    
    public Guid? SpecialtyId { get; set; }
    
    [EnumDataType(typeof(DoctorStatus), ErrorMessage = "Указан недопустимый статус врача.")]
    public DoctorStatus? Status { get; set; }
    
    [Range(1, int.MaxValue, ErrorMessage = "Номер страницы должен быть не меньше 1.")]
    public int Page { get; set; } = 1;
    
    [Range(1, 100, ErrorMessage = "Размер страницы должен быть от 1 до 100.")]
    public int PageSize { get; set; } = 20;
}