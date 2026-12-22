using Microsoft.AspNetCore.Identity;
using KitWeb.Application.Common.Results;

namespace KitWeb.Infrastructure.Identity;

internal static class IdentityErrorExtensions
{
    /// <summary>Convierte los errores de ASP.NET Identity en un Error de validación.</summary>
    public static Error ToError(this IEnumerable<IdentityError> errors)
    {
        var details = errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
        return Error.Validation("Identity.Validation", "Uno o más errores de validación.", details);
    }
}
