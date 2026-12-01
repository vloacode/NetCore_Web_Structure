using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;
#if (hasParent)
using KitWeb.Domain.Common;
#endif
using KitWeb.Features.KitEntities;
#if (hasParent)
using KitWeb.Features.ParentFeature;
#endif

namespace KitWeb.IntegrationTests;

/// <summary>Casos mínimos por entidad (standards/12): por las páginas reales, con antiforgery. Agregar uno por criterio de aceptación.</summary>
[Collection(nameof(WebCollection))]
public sealed class KitEntitiesPagesTests(WebFactory factory) : IAsyncLifetime
{
    private const string Root = "/KitEntities";

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Create_Valid_RedirectsToDetailsAndSaves()
    {
        var browser = await CreateBrowserAsync();

        var response = await browser.SubmitFormAsync($"{Root}/Create", await ValidFormAsync("Uno"));

        response.ShouldRedirectTo($"{Root}/Details/");
        (await factory.QueryAsync(db => db.Set<KitEntity>().CountAsync(e => e.Name == "Uno"))).ShouldBe(1);
    }

    [Fact]
    public async Task Create_WithoutName_ShowsValidationError()
    {
        var browser = await CreateBrowserAsync();
        var form = await ValidFormAsync(string.Empty);

        var response = await browser.SubmitFormAsync($"{Root}/Create", form);

        await response.ShouldShowErrorAsync("'Nombre'");
        (await factory.QueryAsync(db => db.Set<KitEntity>().CountAsync())).ShouldBe(0);
    }
#if (code)

    [Fact]
    public async Task Create_WithDuplicateCode_ShowsConflict()
    {
        var browser = await CreateBrowserAsync();
        (await browser.SubmitFormAsync($"{Root}/Create", await ValidFormAsync("Uno"))).ShouldRedirectTo($"{Root}/Details/");

        var duplicate = await browser.SubmitFormAsync($"{Root}/Create", await ValidFormAsync("Dos"));

        await duplicate.ShouldShowErrorAsync("Ya existe un registro con código");
    }
#endif

    [Fact]
    public async Task Edit_WithStaleRowVersion_ShowsConcurrencyError()
    {
        var browser = await CreateBrowserAsync();
        var entity = await SeedAsync("Original");
        var editUrl = $"{Root}/Edit/{entity.Id}";
        var staleForm = await browser.GetDocumentAsync(editUrl);   // el usuario abre el formulario…

        // …y otro usuario guarda antes que él.
        (await browser.SubmitFormAsync(editUrl, new Dictionary<string, string> { ["Input.Name"] = "Del otro" }))
            .ShouldRedirectTo($"{Root}/Details/");

        var staleRowVersion = staleForm.QuerySelector("input[name='Input.RowVersion']")!.GetAttribute("value")!;
        var response = await browser.SubmitFormAsync(editUrl, new Dictionary<string, string>
        {
            ["Input.Name"] = "Mío",
            ["Input.RowVersion"] = staleRowVersion
        });

        await response.ShouldShowErrorAsync("fue modificado por otro usuario");
    }

    [Fact]
    public async Task Delete_SoftDeletesAndHidesFromList()
    {
        var browser = await CreateBrowserAsync();
        var entity = await SeedAsync("Borrable");

        var response = await browser.SubmitFormAsync($"{Root}/Delete/{entity.Id}", new Dictionary<string, string>());

        response.ShouldRedirectTo(Root);
        (await factory.QueryAsync(db => db.Set<KitEntity>().IgnoreQueryFilters().SingleAsync(e => e.Id == entity.Id))).IsDeleted.ShouldBeTrue();
        (await browser.GetDocumentAsync(Root)).Body!.TextContent.ShouldNotContain("Borrable");
    }

    [Fact]
    public async Task Index_WithSearch_FiltersResults()
    {
        var browser = await CreateBrowserAsync();
        await SeedAsync("Alfa");
        await SeedAsync("Beta");

        var page = await browser.GetDocumentAsync($"{Root}?Filter.Search=alf");

        page.Body!.TextContent.ShouldContain("Alfa");
        page.Body.TextContent.ShouldNotContain("Beta");
    }

    [Fact]
    public async Task Details_WhenMissing_Returns404()
    {
        var browser = await CreateBrowserAsync();

        var response = await browser.GetAsync($"{Root}/Details/{default(EntityKey)}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
#if (security)

    [Fact]
    public async Task Index_WithoutSession_RedirectsToLogin()
    {
        var response = await factory.CreateBrowser().GetAsync(Root, TestContext.Current.CancellationToken);

        response.ShouldRedirectTo("/Account/Login");
    }

    [Fact]
    public async Task Create_AsUserWithoutPermission_RedirectsToAccessDenied()
    {
        var browser = await factory.CreateUserBrowserAsync();

        var response = await browser.GetAsync($"{Root}/Create", TestContext.Current.CancellationToken);

        response.ShouldRedirectTo("/Account/AccessDenied");
    }
#endif

    /// <summary>Formulario válido: adaptar a las propiedades reales de la entidad.</summary>
#if (hasParent)
    private async Task<Dictionary<string, string>> ValidFormAsync(string name)
    {
        var form = new Dictionary<string, string> { ["Input.Name"] = name, ["Input.KitParentId"] = (await ParentIdAsync()).ToInvariantString() };
#if (code)
        form["Input.Code"] = "A-1";
#endif
        return form;
    }
#else
    private static Task<Dictionary<string, string>> ValidFormAsync(string name)
    {
        var form = new Dictionary<string, string> { ["Input.Name"] = name };
#if (code)
        form["Input.Code"] = "A-1";
#endif
        return Task.FromResult(form);
    }
#endif

#if (hasParent)
    private KitParent? _parent;

    /// <summary>Un padre por test. Si KitParent tiene más campos obligatorios (Code…), completarlos aquí.</summary>
    private async Task<EntityKey> ParentIdAsync() => (_parent ??= await factory.SeedAsync(new KitParent { Name = "Padre" })).Id;

#endif
    private async Task<KitEntity> SeedAsync(string name)
    {
        var entity = new KitEntity { Name = name };
#if (code)
        entity.Code = name.ToUpperInvariant();
#endif
#if (hasParent)
        entity.KitParentId = await ParentIdAsync();
#endif
        return await factory.SeedAsync(entity);
    }
#if (security)

    private Task<HttpClient> CreateBrowserAsync() => factory.CreateAdminBrowserAsync();
#else

    private Task<HttpClient> CreateBrowserAsync() => Task.FromResult(factory.CreateBrowser());
#endif
}
