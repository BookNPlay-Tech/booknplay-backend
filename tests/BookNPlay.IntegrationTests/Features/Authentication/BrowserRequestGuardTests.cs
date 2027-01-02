using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookNPlay.IntegrationTests.Fixtures;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class BrowserRequestGuardTests(IntegrationTestFixture fixture)
{
    private static readonly object InvalidRegistration = new
    {
        username = "ab",
        password = "short",
        fullName = " ",
        city = "K",
        phoneNumber = "12345"
    };

    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("http://127.0.0.1:5173")]
    [InlineData("http://localhost:3000")]
    public async Task AllowedBrowserOriginWithHeader_PassesGuard(string origin)
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(InvalidRegistration)
        };
        request.Headers.Add("Origin", origin);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MissingBrowserHeader_ReturnsActionableJson403()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Remove("X-BookNPlay");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(InvalidRegistration)
        };
        request.Headers.Add("Origin", "http://localhost:5173");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("browser_request_rejected", body.RootElement.GetProperty("code").GetString());
        Assert.Contains("Reload", body.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task DisallowedOrigin_Returns403EvenWithBrowserHeader()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(InvalidRegistration)
        };
        request.Headers.Add("Origin", "http://untrusted.example");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("browser_request_rejected", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Preflight_AllowsLocalOriginAndAuthHeaders()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/password");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,x-booknplay");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            "http://localhost:5173",
            response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
