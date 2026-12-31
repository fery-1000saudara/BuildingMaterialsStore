namespace BuildingMaterialsStore.Domain.Users;

public sealed record UserAccount(
    string Id,
    string Email,
    string FullName,
    bool EmailConfirmed);
