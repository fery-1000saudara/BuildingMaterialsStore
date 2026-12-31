using BuildingMaterialsStore.Domain.Users;

namespace BuildingMaterialsStore.Application.Auth.Abstractions;

public interface IAuthNotificationService
{
    Task SendEmailVerificationAsync(
        UserAccount user,
        string token,
        CancellationToken cancellationToken);

    Task SendPasswordResetAsync(
        UserAccount user,
        string token,
        CancellationToken cancellationToken);
}
