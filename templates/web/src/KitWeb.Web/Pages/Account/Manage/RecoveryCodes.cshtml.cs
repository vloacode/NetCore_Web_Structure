using Microsoft.AspNetCore.Mvc;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account.Manage;

/// <summary>Muestra una sola vez los códigos recién generados (llegan por TempData, cifrado con Data Protection).</summary>
public sealed class RecoveryCodesModel : KitPageModel
{
    public const string TempDataKey = "RecoveryCodes";

    public IReadOnlyList<string> Codes { get; private set; } = [];

    public IActionResult OnGet()
    {
        if (TempData[TempDataKey] is not string codes)
            return RedirectToPage("./TwoFactor");
        Codes = codes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Page();
    }
}
