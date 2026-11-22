namespace GastroSpot.Shared.Services;

/// <summary>
/// Wynik zapytania stronicowanego. Numer strony jest liczony od 1.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public static (int PageNumber, int PageSize) Normalize(int pageNumber, int pageSize)
        => (Math.Max(1, pageNumber), Math.Clamp(pageSize, 1, 200));
}
