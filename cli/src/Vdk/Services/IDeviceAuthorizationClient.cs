using Vdk.Models;

namespace Vdk.Services;

public interface IDeviceAuthorizationClient
{
    Task<AuthToken> LoginAsync(CancellationToken cancellationToken = default);
}
