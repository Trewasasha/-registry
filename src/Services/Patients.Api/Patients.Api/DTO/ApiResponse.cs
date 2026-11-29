using System.Runtime.InteropServices.JavaScript;

namespace Patients.Api.DTO;

public record ApiResponse<T>(
    bool Success,
    T? Data,
    List<ErrorDetail>? Errors)
{
    public static ApiResponse<T> Ok(T data) => new(true, data, null);
    
    public static ApiResponse<T> Error(List<ErrorDetail> error) => new(false, default, error);

    public static ApiResponse<T> Error(string code, string message, string? field = null)
    {
        List<ErrorDetail> error = [new ErrorDetail(code, message, field) ];
        return Error(error);
    }
}