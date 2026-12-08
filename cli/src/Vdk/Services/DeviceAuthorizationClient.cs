using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vdk.Constants;
using Vdk.Models;

namespace Vdk.Services;

public sealed class DeviceAuthorizationClient : IDeviceAuthorizationClient
{
    private readonly HttpClient _http;
    private readonly IConsole _console;

    public DeviceAuthorizationClient(HttpClient http, IConsole console)
    {
        _http = http;
        _console = console;
    }

    public async Task<AuthToken> LoginAsync(CancellationToken cancellationToken = default)
    {
        var discovery = await _http.GetFromJsonAsync<DiscoveryDocument>(
            $"{Defaults.IdentityProviderIssuer}.well-known/openid-configuration", cancellationToken)
            ?? throw new InvalidOperationException("The IDP returned no discovery document.");

        if (string.IsNullOrWhiteSpace(discovery.DeviceAuthorizationEndpoint) || string.IsNullOrWhiteSpace(discovery.TokenEndpoint))
            throw new InvalidOperationException("The configured IDP does not advertise device authorization.");

        using var deviceResponse = await _http.PostAsync(
            discovery.DeviceAuthorizationEndpoint,
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = Defaults.IdentityProviderClientId,
                ["scope"] = Defaults.IdentityProviderScope
            }), cancellationToken);
        deviceResponse.EnsureSuccessStatusCode();
        var device = await deviceResponse.Content.ReadFromJsonAsync<DeviceCodeResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The IDP returned no device code.");

        _console.WriteLine("Open {0} and enter code {1} to authenticate.", device.VerificationUri, device.UserCode);

        var interval = TimeSpan.FromSeconds(Math.Max(device.Interval, 1));
        while (true)
        {
            await Task.Delay(interval, cancellationToken);
            using var tokenResponse = await _http.PostAsync(
                discovery.TokenEndpoint,
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code",
                    ["device_code"] = device.DeviceCode,
                    ["client_id"] = Defaults.IdentityProviderClientId
                }), cancellationToken);

            var token = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellationToken);
            if (tokenResponse.IsSuccessStatusCode && token is not null)
            {
                if (string.IsNullOrWhiteSpace(token.AccessToken))
                    throw new InvalidOperationException("The IDP token response did not contain an access token.");
                var claims = ReadJwtClaims(token.AccessToken);
                if (!claims.TryGetValue("sub", out var subject) || string.IsNullOrWhiteSpace(subject) ||
                    !claims.TryGetValue("TenantId", out var tenantId) || !Guid.TryParse(tenantId, out _))
                    throw new InvalidOperationException("The authenticated account has no valid tenant membership.");
                return new AuthToken(token.AccessToken, token.RefreshToken,
                    DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn), subject, tenantId);
            }

            var error = token?.Error;
            if (error is "authorization_pending") continue;
            if (error is "slow_down") { interval += TimeSpan.FromSeconds(5); continue; }
            throw new InvalidOperationException($"Device authentication failed{(string.IsNullOrWhiteSpace(error) ? "." : $": {error}")}.");
        }
    }

    private static Dictionary<string, string> ReadJwtClaims(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3) throw new InvalidOperationException("The IDP returned an invalid access token.");
        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
        return document.RootElement.EnumerateObject()
            .Where(property => property.Value.ValueKind == JsonValueKind.String)
            .ToDictionary(property => property.Name, property => property.Value.GetString()!);
    }

    private sealed class DiscoveryDocument
    {
        [JsonPropertyName("device_authorization_endpoint")] public string? DeviceAuthorizationEndpoint { get; set; }
        [JsonPropertyName("token_endpoint")] public string? TokenEndpoint { get; set; }
    }

    private sealed class DeviceCodeResponse
    {
        [JsonPropertyName("device_code")] public string DeviceCode { get; set; } = "";
        [JsonPropertyName("user_code")] public string UserCode { get; set; } = "";
        [JsonPropertyName("verification_uri")] public string VerificationUri { get; set; } = "";
        [JsonPropertyName("verification_uri_complete")] public string? VerificationUriComplete { get; set; }
        [JsonPropertyName("interval")] public int Interval { get; set; } = 5;
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")] public string? AccessToken { get; set; }
        [JsonPropertyName("refresh_token")] public string? RefreshToken { get; set; }
        [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
        [JsonPropertyName("error")] public string? Error { get; set; }
    }
}
