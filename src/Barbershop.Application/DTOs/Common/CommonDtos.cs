namespace Barbershop.Application.DTOs.Common;

public sealed record PagedQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? ActiveOnly = null);

public sealed record PagedResult<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);

public sealed record MessageResponse(string Message);
