using System.Globalization;

namespace KitWeb.Web.Formatting;

/// <summary>
/// Muestra fechas UTC en la zona horaria del sitio (App:TimeZone, IANA: "America/Puerto_Rico", "America/Mexico_City"…).
/// La BD y los services trabajan siempre en UTC; solo la vista convierte. En las vistas: <c>@inject DisplayTime Time</c>.
/// </summary>
public sealed class DisplayTime(IConfiguration configuration)
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(configuration["App:TimeZone"] ?? "UTC");

    public DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _zone);

    public string Format(DateTime? utc, string format = "g")
        => utc is null ? string.Empty : ToLocal(utc.Value).ToString(format, CultureInfo.CurrentCulture);

    public string Format(DateTimeOffset? value, string format = "g")
        => value is null ? string.Empty : Format(value.Value.UtcDateTime, format);
}
