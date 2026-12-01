using System.ComponentModel.DataAnnotations;

namespace Patients.Api.DTO;

/// <summary>Общие поля и правила валидации для создания и обновления карточки пациента.</summary>
public abstract record PatientRequestBase : IValidatableObject
{
    private const string NamePattern = @"^\p{L}[\p{L}\s'.\-]*$";
    private static readonly DateOnly MinBirthDate = new(1900, 1, 1);

    [Required(ErrorMessage = "Фамилия обязательна.")]
    [MaxLength(100, ErrorMessage = "Фамилия не должна быть длиннее 100 символов.")]
    [RegularExpression(NamePattern, ErrorMessage = "Фамилия содержит недопустимые символы.")]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Имя обязательно.")]
    [MaxLength(100, ErrorMessage = "Имя не должно быть длиннее 100 символов.")]
    [RegularExpression(NamePattern, ErrorMessage = "Имя содержит недопустимые символы.")]
    public string FirstName { get; init; } = string.Empty;

    [MaxLength(100, ErrorMessage = "Отчество не должно быть длиннее 100 символов.")]
    [RegularExpression(NamePattern, ErrorMessage = "Отчество содержит недопустимые символы.")]
    public string? MiddleName { get; init; }

    [Required(ErrorMessage = "Дата рождения обязательна.")]
    public DateOnly? BirthDate { get; init; }

    [RegularExpression(@"^\+?[0-9]{10,15}$", ErrorMessage = "Телефон: от 10 до 15 цифр, допустим ведущий '+'.")]
    [MaxLength(20, ErrorMessage = "Телефон не должен быть длиннее 20 символов.")]
    public string? Phone { get; init; }

    [RegularExpression(@"^[0-9]{16}$", ErrorMessage = "Номер полиса ОМС должен состоять из 16 цифр.")]
    public string? PolicyNumber { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate is { } birthDate)
        {
            if (birthDate > DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(1)))
            {
                yield return new ValidationResult("Дата рождения не может быть в будущем.", [nameof(BirthDate)]);
            }
            else if (birthDate < MinBirthDate)
            {
                yield return new ValidationResult("Дата рождения не может быть раньше 01.01.1900.", [nameof(BirthDate)]);
            }
        }
    }
}
