using System.ComponentModel.DataAnnotations;

namespace Patients.Api.DTO;

/// <summary>Параметры поиска (query-строка). Достаточно любого одного критерия.</summary>
public sealed class SearchPatientRequest
{
    [MaxLength(200, ErrorMessage = "Строка поиска не должна быть длиннее 200 символов.")]
    public string? SearchString { get; set; }

    [MaxLength(16, ErrorMessage = "Номер полиса ОМС не должен быть длиннее 16 символов.")]
    public string? PolicyNumber { get; set; }

    public DateOnly? BirthDate { get; set; }

    [Range(1, 100000, ErrorMessage = "Номер страницы: от 1 до 100000.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Размер страницы: от 1 до 100.")]
    public int PageSize { get; set; } = 50;
}
