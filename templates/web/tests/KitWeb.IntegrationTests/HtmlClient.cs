using System.Net;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Shouldly;

namespace KitWeb.IntegrationTests;

/// <summary>
/// Navegación de pruebas sobre HTML real: lee la página con AngleSharp y envía sus formularios con el token
/// antiforgery que la propia página emitió (sin el token, Razor Pages responde 400).
/// </summary>
public static class HtmlClient
{
    public static async Task<IHtmlDocument> GetDocumentAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, $"GET {url}");
        return await ParseAsync(response);
    }

    public static async Task<IHtmlDocument> ParseAsync(HttpResponseMessage response)
    {
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var context = BrowsingContext.New(Configuration.Default);
        return (IHtmlDocument)await context.OpenAsync(r => r.Content(html), TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Abre <paramref name="url"/>, toma el formulario POST (el primero, o el que coincida con <paramref name="formSelector"/>)
    /// y lo envía con sus campos ocultos + <paramref name="fields"/>.
    /// </summary>
    public static async Task<HttpResponseMessage> SubmitFormAsync(this HttpClient client, string url,
        IReadOnlyDictionary<string, string> fields, string formSelector = "main form[method=post]")
    {
        var document = await client.GetDocumentAsync(url);
        var form = document.QuerySelector<IHtmlFormElement>(formSelector)
                   ?? throw new InvalidOperationException($"No hay formulario '{formSelector}' en {url}");

        // Campos que el navegador enviaría tal cual: ocultos, texto prellenado y casillas marcadas.
        var values = form.QuerySelectorAll<IHtmlInputElement>("input[name]")
            .Where(i => i.Type is not ("submit" or "button" or "file" or "password")
                        && (i.Type is not ("checkbox" or "radio") || i.IsChecked))
            .GroupBy(i => i.Name!)
            .ToDictionary(g => g.Key, g => g.First().Value);
        foreach (var select in form.QuerySelectorAll<IHtmlSelectElement>("select[name]"))
            values[select.Name!] = select.Value ?? string.Empty;
        foreach (var (key, value) in fields)
            values[key] = value;

        var action = string.IsNullOrEmpty(form.GetAttribute("action")) ? url : form.GetAttribute("action")!;
        return await client.PostAsync(action, new FormUrlEncodedContent(values), TestContext.Current.CancellationToken);
    }

    /// <summary>Redirección del patrón PRG: 302 hacia una URL que contiene <paramref name="expected"/>.</summary>
    public static void ShouldRedirectTo(this HttpResponseMessage response, string expected)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldContain(expected, Case.Insensitive);
    }

    /// <summary>El formulario volvió a pintarse (200, sin redirección) con el mensaje de error esperado.</summary>
    public static async Task ShouldShowErrorAsync(this HttpResponseMessage response, string message)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var document = await ParseAsync(response);
        var errors = string.Join(" | ", document
            .QuerySelectorAll(".validation-summary-errors li, .field-validation-error, .text-danger")
            .Select(e => e.TextContent.Trim()));
        errors.ShouldContain(message);
    }
}
