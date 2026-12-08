using Vdk.Models;

namespace Vdk.Services;

public interface IAuthTokenStore
{
    AuthToken? Read();
    void Write(AuthToken token);
    void Delete();
}
