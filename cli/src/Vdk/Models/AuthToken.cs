namespace Vdk.Models;

public sealed record AuthToken(
    string AccessToken,
    string? RefreshToken,
    DateTimeOffset ExpiresAt,
    string Subject,
    string TenantId);
