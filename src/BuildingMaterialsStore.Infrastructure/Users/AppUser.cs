using Microsoft.AspNetCore.Identity;

namespace BuildingMaterialsStore.Infrastructure.Users;

public sealed class AppUser : IdentityUser
{
    public required string FullName { get; set; }
}
