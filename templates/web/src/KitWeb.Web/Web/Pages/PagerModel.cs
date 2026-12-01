using System.Globalization;
using KitWeb.Application.Common.Paging;

namespace KitWeb.Web.Pages;

/// <summary>Modelo del partial _Pager: página actual, total y los filtros del query string para armar los enlaces.</summary>
public sealed class PagerModel
{
    private const int Window = 2;   // páginas visibles a cada lado de la actual
    private readonly Dictionary<string, string> _query;

    private PagerModel(int pageNumber, int totalPages, int totalCount, Dictionary<string, string> query)
    {
        PageNumber = pageNumber;
        TotalPages = totalPages;
        TotalCount = totalCount;
        _query = query;
    }

    public int PageNumber { get; }
    public int TotalPages { get; }
    public int TotalCount { get; }
    public int FirstPage => Math.Max(1, PageNumber - Window);
    public int LastPage => Math.Min(TotalPages, PageNumber + Window);

    public static PagerModel From<T>(PagedResult<T> page, IQueryCollection query)
        => new(page.PageNumber, page.TotalPages, page.TotalCount,
            query.Where(q => !string.Equals(q.Key, nameof(PaginationParams.PageNumber), StringComparison.OrdinalIgnoreCase))
                 .ToDictionary(q => q.Key, q => q.Value.ToString(), StringComparer.OrdinalIgnoreCase));

    /// <summary>Valores de ruta para el enlace a <paramref name="page"/> (asp-all-route-data).</summary>
    public IDictionary<string, string> For(int page)
        => new Dictionary<string, string>(_query, StringComparer.OrdinalIgnoreCase)
        {
            [nameof(PaginationParams.PageNumber)] = page.ToString(CultureInfo.InvariantCulture)
        };
}
