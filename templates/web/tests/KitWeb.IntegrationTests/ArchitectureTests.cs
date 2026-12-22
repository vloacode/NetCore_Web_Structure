using System.Reflection;
#if (security)
using Microsoft.AspNetCore.Authorization;
#endif
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using KitWeb.Application.Abstractions.Persistence;
using KitWeb.Application.Common.Results;
using KitWeb.Domain.Common;
using KitWeb.Infrastructure.Persistence;

namespace KitWeb.IntegrationTests;

/// <summary>
/// Reglas de oro del kit (AGENTS.md, standards/01) comprobadas sobre el código real. Si una entidad, un service o una página
/// nueva se aparta del molde, estos tests fallan con la lista de lo que hay que corregir. No usan base de datos.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly Assembly _web = typeof(Program).Assembly;
    private const string FeaturesNamespace = "KitWeb.Features";

    private static IEnumerable<Type> ConcreteTypes => _web.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false });

    private static IEnumerable<Type> PageModels => ConcreteTypes.Where(t => typeof(PageModel).IsAssignableFrom(t));

    [Fact]
    public static void PageModels_DoNotDependOnPersistence()
    {
        var forbidden = new[] { typeof(DbContext), typeof(IUnitOfWork), typeof(IRepository<>) };

        var violations = PageModels
            .SelectMany(t => t.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => (Page: t, p.ParameterType)))
            .Where(x => forbidden.Any(f => f.IsAssignableFrom(x.ParameterType)
                                           || (x.ParameterType.IsGenericType && x.ParameterType.GetGenericTypeDefinition() == f)))
            .Select(x => $"{x.Page.Name} recibe {x.ParameterType.Name}: una página solo llama a services (PageModel → Service → UoW)");

        violations.ShouldBeEmpty();
    }

    [Fact]
    public static void FeatureServices_ImplementTheirInterface()
    {
        var violations = ConcreteTypes
            .Where(t => t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true
                        && t.Name.EndsWith("Service", StringComparison.Ordinal)
                        && t.GetInterface("I" + t.Name) is null)
            .Select(t => $"{t.Name} no implementa I{t.Name}: AddApplication() no lo registraría");

        violations.ShouldBeEmpty();
    }

    [Fact]
    public static void FeatureServiceMethods_ReturnResult()
    {
        var violations = ConcreteTypes
            .Where(t => t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true)
            .Select(t => t.GetInterface("I" + t.Name))
            .OfType<Type>()
            .SelectMany(i => i.GetMethods().Select(m => (Interface: i, Method: m)))
            .Where(x => !ReturnsResult(x.Method.ReturnType))
            .Select(x => $"{x.Interface.Name}.{x.Method.Name} devuelve {x.Method.ReturnType.Name}: debe devolver Task<Result> o Task<Result<T>>");

        violations.ShouldBeEmpty();
    }

    [Fact]
    public static void FeatureServices_DoNotReceiveDbContext()
    {
        var violations = ConcreteTypes
            .Where(t => t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true
                        && t.Name.EndsWith("Service", StringComparison.Ordinal))
            .Where(t => t.GetConstructors().SelectMany(c => c.GetParameters()).Any(p => typeof(DbContext).IsAssignableFrom(p.ParameterType)))
            .Select(t => $"{t.Name} recibe un DbContext: debe recibir IUnitOfWork y pedirle los repositorios");

        violations.ShouldBeEmpty();
    }

    [Fact]
    public static void FeatureServiceMethods_ReceiveCancellationToken()
    {
        var violations = FeatureServiceMethods
            .Where(m => m.GetParameters().All(p => p.ParameterType != typeof(CancellationToken)))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name} no recibe CancellationToken");

        violations.ShouldBeEmpty();
    }

    [Fact]
    public static void FeatureServiceContracts_DoNotExposeEntities()
    {
        var violations = FeatureServiceMethods
            .SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType).SelectMany(ExposedTypes)
                .Where(t => typeof(BaseEntity).IsAssignableFrom(t))
                .Distinct()
                .Select(t => $"{m.DeclaringType!.Name}.{m.Name} expone la entidad {t.Name}: usar un DTO o un request"));

        violations.ShouldBeEmpty();
    }

    [Fact]
    public static void Entities_HaveDbSetAndConfiguration()
    {
        var dbSets = typeof(AppDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(p => p.PropertyType.GetGenericArguments()[0])
            .ToHashSet();
        var configured = ConcreteTypes
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>))
            .Select(i => i.GetGenericArguments()[0])
            .ToHashSet();

        var violations = ConcreteTypes
            .Where(t => t.IsSubclassOf(typeof(BaseEntity)))
            .SelectMany(t => new[]
            {
                dbSets.Contains(t) ? null : $"{t.Name} no tiene DbSet en AppDbContext (copiar el comentario REGISTRO)",
                configured.Contains(t) ? null : $"{t.Name} no tiene IEntityTypeConfiguration"
            })
            .OfType<string>();

        violations.ShouldBeEmpty();
    }

    [Fact]
    public static void Handlers_DoNotDeclareAuthorizationAttributes()
    {
        // Razor Pages ignora los filtros de autorización en OnGet/OnPost: un [Authorize] ahí da una falsa sensación de seguridad.
        var violations = PageModels
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => (Page: t, Handler: m)))
            .Where(x => x.Handler.Name.StartsWith("On", StringComparison.Ordinal)
                        && x.Handler.GetCustomAttributes(true).Any(a => a is Microsoft.AspNetCore.Authorization.IAuthorizeData))
            .Select(x => $"{x.Page.Name}.{x.Handler.Name} tiene un atributo de autorización: va en la clase del PageModel");

        violations.ShouldBeEmpty();
    }
#if (security)

    [Fact]
    public static void BusinessPages_DeclarePermission()
    {
        // Fuera de Account/ y de las páginas base, toda página declara su permiso (o [AllowAnonymous] explícito).
        var exempt = new[] { "KitWeb.Pages.Account", "KitWeb.Pages.Shared" };
        var basePages = new[] { "KitWeb.Pages.IndexModel", "KitWeb.Pages.ErrorModel", "KitWeb.Pages.StatusModel" };

        var violations = PageModels
            .Where(t => t.Namespace is { } ns && ns.StartsWith("KitWeb.Pages", StringComparison.Ordinal)
                        && !exempt.Any(e => ns.StartsWith(e, StringComparison.Ordinal))
                        && !basePages.Contains(t.FullName))
            .Where(t => !t.GetCustomAttributes(true).OfType<IAuthorizeData>().Any()
                        && !t.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any())
            .Select(t => $"{t.FullName} no tiene [HasPermission] (ni [AllowAnonymous] explícito)");

        violations.ShouldBeEmpty();
    }
#endif

    private static IEnumerable<MethodInfo> FeatureServiceMethods => ConcreteTypes
        .Where(t => t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true)
        .Select(t => t.GetInterface("I" + t.Name))
        .OfType<Type>()
        .SelectMany(i => i.GetMethods());

    /// <summary>El tipo, sus argumentos genéricos (Task, Result, PagedResult, listas) y los de las propiedades de sus DTOs.</summary>
    private static HashSet<Type> ExposedTypes(Type type)
    {
        var found = new HashSet<Type>();
        var pending = new Stack<Type>([type]);
        while (pending.TryPop(out var current))
        {
            if (!found.Add(current)) continue;
            if (current.HasElementType) pending.Push(current.GetElementType()!);
            foreach (var argument in current.GetGenericArguments()) pending.Push(argument);
            if (current.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true)
                foreach (var property in current.GetProperties()) pending.Push(property.PropertyType);
        }
        return found;
    }

    private static bool ReturnsResult(Type type)
        => type.IsGenericType
           && type.GetGenericTypeDefinition() == typeof(Task<>)
           && typeof(Result).IsAssignableFrom(type.GetGenericArguments()[0]);
}
