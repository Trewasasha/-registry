namespace Doctors.Api.DTO;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount);