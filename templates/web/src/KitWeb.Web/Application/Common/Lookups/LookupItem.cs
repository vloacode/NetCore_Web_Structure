namespace KitWeb.Application.Common.Lookups;

/// <summary>Opción de una lista desplegable (Id + texto). La devuelven los services con GetOptionsAsync para los formularios de los hijos.</summary>
public sealed record LookupItem(EntityKey Id, string Text);
