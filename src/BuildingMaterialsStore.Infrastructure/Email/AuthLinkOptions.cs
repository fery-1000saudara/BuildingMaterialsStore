namespace BuildingMaterialsStore.Infrastructure.Email;

public sealed class AuthLinkOptions
{
    public const string SectionName = "Auth";

    public string PublicBaseUrl { get; set; } = string.Empty;
    public string PasswordResetUrl { get; set; } = string.Empty;
}
