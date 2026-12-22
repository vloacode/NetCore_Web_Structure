using KitWeb.Application.Common.Security;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class AccessDeniedModel(IConfiguration configuration) : KitPageModel
{
    public bool NeedsTwoFactor => AdminTwoFactor.IsMissing(User, configuration);

    public void OnGet()
    {
    }
}
