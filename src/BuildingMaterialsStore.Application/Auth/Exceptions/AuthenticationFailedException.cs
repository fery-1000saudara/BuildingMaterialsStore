namespace BuildingMaterialsStore.Application.Auth.Exceptions;

public sealed class AuthenticationFailedException(
    string message = "Invalid credentials or email not verified.")
    : Exception(message);
