using System.Net;
using System.Text.Json;
using BookNPlay.IntegrationTests.Fixtures;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class SwaggerUiTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task TryItOut_AddsBrowserRequestHeaderToSameOriginWrites()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/swagger/index.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoCache);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var script = await response.Content.ReadAsStringAsync();
        Assert.Contains("X-BookNPlay", script);
        Assert.Contains("url.origin === window.location.origin", script);
        Assert.Contains("request.method.toUpperCase()", script);
    }

    [Fact]
    public async Task Swagger_RequiresBearerOnlyAfterAuthentication()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(document.RootElement.TryGetProperty("security", out _));

        var paths = document.RootElement.GetProperty("paths");
        Assert.False(RequiresBearer(paths, "/api/auth/register", "post"));
        Assert.False(RequiresBearer(paths, "/api/auth/password", "post"));
        Assert.False(RequiresBearer(paths, "/api/auth/otp/send", "post"));
        Assert.False(RequiresBearer(paths, "/api/auth/otp/verify", "post"));
        Assert.False(RequiresBearer(paths, "/api/auth/google", "post"));
        Assert.True(RequiresBearer(paths, "/api/auth/me", "get"));
        Assert.True(RequiresBearer(paths, "/api/auth/profile", "put"));
        Assert.True(RequiresBearer(paths, "/api/auth/link/google", "post"));

        var verifySchema = document.RootElement.GetProperty("components")
            .GetProperty("schemas").GetProperty("VerifyAuthOtpRequest");
        Assert.Contains(verifySchema.GetProperty("required").EnumerateArray(),
            property => property.GetString() == "otp");
    }

    private static bool RequiresBearer(JsonElement paths, string path, string method)
    {
        var operation = paths.GetProperty(path).GetProperty(method);
        return operation.TryGetProperty("security", out var requirements)
            && requirements.EnumerateArray().Any(
                requirement => requirement.TryGetProperty("Bearer", out _));
    }
}
