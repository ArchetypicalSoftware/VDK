using System.CommandLine;
using Vdk.Services;

namespace Vdk.Commands;

public sealed class LoginCommand : Command
{
    public LoginCommand(IDeviceAuthorizationClient authorization, IAuthTokenStore tokenStore, IConsole console)
        : base("login", "Authenticate VDK with the Vega development identity provider")
    {
        SetAction(async _ =>
        {
            try
            {
                var token = await authorization.LoginAsync();
                tokenStore.Write(token);
                console.WriteLine("Authentication succeeded.");
            }
            catch (Exception ex)
            {
                console.WriteError($"Login failed: {ex.Message}");
            }
        });
    }
}
