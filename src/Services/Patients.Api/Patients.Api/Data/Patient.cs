namespace Patients.Api.Data;

public class Patient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public string FirstName { get; set; } = string.Empty;
    
    public string LastName { get; set; } = string.Empty;
    
    public string MiddleName { get; set; } = string.Empty;
    
    public DateOnly BirthDate { get; set; }
    
    public string? PoliceNumber { get; set; }
    
    public string? PhoneNumber { get; set; }
    
    public bool IsDeleted { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
}