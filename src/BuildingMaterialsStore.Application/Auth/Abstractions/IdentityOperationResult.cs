namespace BuildingMaterialsStore.Application.Auth.Abstractions;

public sealed record IdentityOperationResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static IdentityOperationResult Success() => new(true, []);

    public static IdentityOperationResult Failure(IEnumerable<string> errors) =>
        new(false, errors.ToArray());
}
