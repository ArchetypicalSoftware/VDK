using System.Text.Json;

namespace Vdk.Constants;

public static class Defaults
{
    public static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        IncludeFields = false, 
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, 
        PropertyNameCaseInsensitive = true
    };

    public const string ClusterName = "vdk";
    public const string KubeApiVersion = "1.32";
    public const int ControlPlaneNodes = 1;
    public const int WorkerNodes = 2;

    public const string ConfigDirectoryName = "config";
    public const string KindVersionInfoFileName = "kind.version.info.json";
    public const int KindVersionInfoCacheMinutes = 1440;

    // Deliberately fixed for the dev build. Production will be a separate build
    // with a different issuer/client registration; this is not a user override.
    public const string IdentityProviderIssuer = "https://idp.dev.archetypical.ai/oidc/";
    public const string IdentityProviderClientId = "vdk-cli";
    public const string IdentityProviderScope = "openid offline_access";
    public const string AuthTokenFileName = "auth.token";
}
