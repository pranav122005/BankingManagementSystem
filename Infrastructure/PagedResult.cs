namespace BankingManagementSystem.Infrastructure;

/// <summary>
/// Generic server-side pagination container for registers and REST API responses.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    public static PagedResult<T> Create(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
        => new(items, Math.Max(1, page), Math.Clamp(pageSize, 1, 200), Math.Max(0, totalCount));
}
