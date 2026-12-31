namespace BuildingMaterialsStore.Application.Auth.Exceptions;

public sealed class InvalidAuthTokenException(
    string message = "The token is invalid, expired, or no longer usable.")
    : Exception(message);
