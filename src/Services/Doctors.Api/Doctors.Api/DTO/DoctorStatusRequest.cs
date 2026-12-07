using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Doctors.Api.Data;

namespace Doctors.Api.DTO;

public class DoctorStatusRequest
{
    [Required(ErrorMessage = "Статус должен быть заполнен.")]
    [EnumDataType(typeof(DoctorStatus), ErrorMessage = "Указан недопустимый статус врача.")]
    public DoctorStatus? Status { get; set; }
}