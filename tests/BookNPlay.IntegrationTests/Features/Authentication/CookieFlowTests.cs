using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.IntegrationTests.Fakes;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class CookieFlowTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task RegistrationValidatesFieldsBeforeCreatingChallenge()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "ab",
            password = "short",
            fullName = " ",
            city = "K",
            phoneNumber = "12345"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Username", body);
        Assert.Contains("Password", body);
        Assert.Contains("FullName", body);
        Assert.Contains("City", body);
        Assert.Contains("PhoneNumber", body);
    }

    [Fact]
    public async Task AccountRequiresBoundOtpAndRotatedCookiesAreSingleUse()
    {
        var delivery = new FakeWhatsAppService();
        using var factory = fixture.CreateFactory(s => s.AddSingleton<IWhatsAppService>(delivery));
        using var client = factory.CreateClient();
        const string phoneNumber = "+919876541234";
        var signup = new { username = "player2026", password = "A long test password", fullName = "New Player", city = "Kochi", phoneNumber };
        var registration = await client.PostAsJsonAsync("/api/auth/register", signup);
        registration.EnsureSuccessStatusCode();
        var challengeId = (await registration.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("challengeId").GetString();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/otp/send", new { challengeId, phoneNumber = "+919876541235" })).StatusCode);
        Assert.Equal(0, delivery.CallCount);
        (await client.PostAsJsonAsync("/api/auth/otp/send", new { challengeId, phoneNumber })).EnsureSuccessStatusCode();
        var verify = new { challengeId, phoneNumber, otp = delivery.LastOtp };
        var login = await client.PostAsJsonAsync("/api/auth/otp/verify", verify);
        login.EnsureSuccessStatusCode();
        var cookies = login.Headers.GetValues("Set-Cookie").ToArray();
        Assert.All(cookies, cookie => Assert.Contains("httponly", cookie.ToLowerInvariant()));
        Assert.DoesNotContain("Token", await login.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/otp/verify", verify)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/auth/register", signup)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/password", new { signup.username, password = "wrong" })).StatusCode);
        (await client.PostAsJsonAsync("/api/auth/password", new { signup.username, signup.password })).EnsureSuccessStatusCode();
        (await client.GetAsync("/api/auth/me")).EnsureSuccessStatusCode();
        (await client.PostAsync("/api/auth/refresh", null)).EnsureSuccessStatusCode();
        using var replay = factory.CreateClient();
        replay.DefaultRequestHeaders.Add("Cookie", cookies.Single(c => c.StartsWith("bnp_refresh=")).Split(';')[0]);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.PostAsync("/api/auth/refresh", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Remove("X-BookNPlay");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
    }
}
