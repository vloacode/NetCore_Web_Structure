using Microsoft.AspNetCore.Identity;

namespace KitWeb.Infrastructure.Identity;

public class AppUser : IdentityUser<EntityKey>
{
#if (keyGuid)
    public AppUser() => Id = Guid.CreateVersion7();
#endif

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public bool IsActive { get; set; } = true;          // desactivación administrativa (distinta del lockout)
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}

public class AppRole : IdentityRole<EntityKey>
{
#if (keyGuid)
    public AppRole() => Id = Guid.CreateVersion7();
    public AppRole(string name) : this() => Name = name;
#else
    public AppRole()
    {
    }

    public AppRole(string name) => Name = name;
#endif

    public string? Description { get; set; }
}
