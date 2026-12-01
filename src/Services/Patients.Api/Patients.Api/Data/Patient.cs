namespace Patients.Api.Data;

public class Patient
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string? MiddleName { get; set; }

    public DateOnly BirthDate { get; set; }

    public string? Phone { get; set; }

    public string? PolicyNumber { get; set; }

    public bool IsDeleted { get; set; }
}
