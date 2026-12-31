namespace BuildingMaterialsStore.Application.Auth.Exceptions;

public sealed class IdentityOperationException(IEnumerable<string> errors)
    : Exception("The identity operation could not be completed.")
{
    public IReadOnlyList<string> Errors { get; } = errors.ToArray();
}
