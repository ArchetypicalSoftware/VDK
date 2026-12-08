using System.Security.Cryptography;
using System.Text.Json;
using Vdk.Constants;
using Vdk.Models;

namespace Vdk.Services;

// The first implementation targets the Windows CLI. It refuses to persist
// secrets on unsupported platforms instead of silently writing plaintext.
public sealed class ProtectedFileAuthTokenStore : IAuthTokenStore
{
    private readonly GlobalConfiguration _configuration;

    public ProtectedFileAuthTokenStore(GlobalConfiguration configuration)
    {
        _configuration = configuration;
    }

    private string Path => System.IO.Path.Combine(_configuration.ConfigDirectoryPath, Defaults.AuthTokenFileName);

    public AuthToken? Read()
    {
        if (!System.OperatingSystem.IsWindows() || !File.Exists(Path)) return null;
        try
        {
            var protectedBytes = Convert.FromBase64String(File.ReadAllText(Path));
            var json = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<AuthToken>(json, Defaults.JsonOptions);
        }
        catch (CryptographicException) { return null; }
        catch (FormatException) { return null; }
        catch (JsonException) { return null; }
    }

    public void Write(AuthToken token)
    {
        if (!System.OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Secure VDK credential storage is not implemented on this platform yet.");

        Directory.CreateDirectory(_configuration.ConfigDirectoryPath);
        var json = JsonSerializer.SerializeToUtf8Bytes(token, Defaults.JsonOptions);
        var protectedBytes = ProtectedData.Protect(json, null, DataProtectionScope.CurrentUser);
        File.WriteAllText(Path, Convert.ToBase64String(protectedBytes));
    }

    public void Delete()
    {
        if (File.Exists(Path)) File.Delete(Path);
    }
}
