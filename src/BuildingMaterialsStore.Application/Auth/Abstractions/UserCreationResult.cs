using BuildingMaterialsStore.Domain.Users;

namespace BuildingMaterialsStore.Application.Auth.Abstractions;

public sealed record UserCreationResult(
    UserAccount? User,
    IReadOnlyList<IdentityErrorInfo> Errors)
{
    public bool Succeeded => User is not null && Errors.Count == 0;

    public static UserCreationResult Created(UserAccount user) => new(user, []);

    public static UserCreationResult Failed(IEnumerable<IdentityErrorInfo> errors) =>
        new(null, errors.ToArray());
}
