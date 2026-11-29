namespace Patients.Api.DTO;

public record ErrorDetail
(
    string Code, 
    string Message, 
    string? Field 
);