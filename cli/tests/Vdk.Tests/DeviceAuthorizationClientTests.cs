using System.Net;
using System.Text;
using Vdk.Services;
using Vdk.Models;
using Moq;
using FluentAssertions;

namespace Vdk.Tests;

public sealed class DeviceAuthorizationClientTests
{
    [Fact]
    public async Task LoginAsync_ExtractsTenantFromTheHydraAccessToken()
    {
        var tenantId = Guid.NewGuid().ToString();
        var accessToken = JwtWithPayload($"{{\"sub\":\"user-1\",\"TenantId\":\"{tenantId}\"}}");
        var handler = new QueueHandler(
            Json("{\"device_authorization_endpoint\":\"https://idp.test/device\",\"token_endpoint\":\"https://idp.test/token\"}"),
            Json("{\"device_code\":\"device-1\",\"user_code\":\"ABCD\",\"verification_uri\":\"https://idp.test/verify\",\"interval\":0}"),
            Json($"{{\"access_token\":\"{accessToken}\",\"refresh_token\":\"refresh-1\",\"expires_in\":300}}"));
        var console = new Mock<IConsole>();
        var client = new DeviceAuthorizationClient(new HttpClient(handler), console.Object);

        var token = await client.LoginAsync();

        token.Subject.Should().Be("user-1");
        token.TenantId.Should().Be(tenantId);
        console.Verify(x => x.WriteLine("Open {0} and enter code {1} to authenticate.", "https://idp.test/verify", "ABCD"), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_RejectsATokenWithoutTenantMembership()
    {
        var accessToken = JwtWithPayload("{\"sub\":\"user-1\"}");
        var handler = new QueueHandler(
            Json("{\"device_authorization_endpoint\":\"https://idp.test/device\",\"token_endpoint\":\"https://idp.test/token\"}"),
            Json("{\"device_code\":\"device-1\",\"user_code\":\"ABCD\",\"verification_uri\":\"https://idp.test/verify\",\"interval\":0}"),
            Json($"{{\"access_token\":\"{accessToken}\",\"expires_in\":300}}"));
        var client = new DeviceAuthorizationClient(new HttpClient(handler), Mock.Of<IConsole>());

        var action = () => client.LoginAsync();

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The authenticated account has no valid tenant membership.");
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private static string JwtWithPayload(string payload) =>
        $"e30.{Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)).TrimEnd('=').Replace('+', '-').Replace('/', '_')}.sig";

    private sealed class QueueHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_responses.Dequeue());
    }
}
