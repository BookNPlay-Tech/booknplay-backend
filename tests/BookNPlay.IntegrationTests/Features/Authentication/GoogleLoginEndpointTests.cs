using System.Net;
using System.Net.Http.Json;
using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using BookNPlay.IntegrationTests.Fakes;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class GoogleLoginEndpointTests : IDisposable
{
    private readonly FakeGoogleTokenValidator _validator = new();
    private readonly FakeGoogleUserProvisioner _provisioner = new();
    private readonly TestApiFactory _factory;

    public GoogleLoginEndpointTests(IntegrationTestFixture fixture)
    {
        _factory = fixture.CreateFactory(services =>
        {
            services.RemoveAll<IGoogleTokenValidator>();
            services.AddSingleton<IGoogleTokenValidator>(_validator);
            services.RemoveAll<IGoogleUserProvisioner>();
            services.AddSingleton<IGoogleUserProvisioner>(_provisioner);
        });
    }

    [Fact]
    public async Task GoogleLogin_InvalidToken_ReturnsUnauthorized()
    {
        _validator.User = null;
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/google",
            new GoogleLoginRequest { IdToken = "invalid-token" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MessageResponse>();
        Assert.Equal("Invalid Google token.", body?.Message);
        Assert.Equal("invalid-token", _validator.LastToken);
    }

    [Fact]
    public async Task GoogleLogin_EmptyToken_ReturnsBadRequest()
    {
        _validator.User = null;
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/google",
            new GoogleLoginRequest { IdToken = string.Empty });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GoogleLogin_InactiveAccount_ReturnsForbidden()
    {
        var googleUser = CreateGoogleUser();
        _validator.User = googleUser;
        _provisioner.Result = new GoogleLoginResult(
            Guid.NewGuid(),
            "Inactive Player",
            googleUser.Email,
            "PLAYER",
            AccountStatus.Suspended,
            IsNewUser: false);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/google",
            new GoogleLoginRequest { IdToken = "valid-token" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MessageResponse>();
        Assert.Equal("Account is not active.", body?.Message);
    }

    [Fact]
    public async Task GoogleLogin_ExistingEmailWithoutProvider_ReturnsLinkRequiredConflict()
    {
        var googleUser = CreateGoogleUser();
        _validator.User = googleUser;
        _provisioner.Result = new GoogleLoginResult(
            Guid.NewGuid(),
            "Existing Player",
            googleUser.Email,
            "PLAYER",
            AccountStatus.Active,
            IsNewUser: false,
            LinkRequired: true,
            LinkChallengeId: "challenge-id");
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/google",
            new GoogleLoginRequest { IdToken = "valid-token" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var body = await response.Content.ReadFromJsonAsync<LinkRequiredResponse>();
        Assert.Equal("google_link_required", body?.Code);
        Assert.Equal("challenge-id", body?.ChallengeId);
    }

    [Fact]
    public async Task GoogleLogin_Success_SetsCookiesAndReturnsProfile()
    {
        var googleUser = CreateGoogleUser();
        using var scope = _factory.Services.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<BookNPlay.Application.Features.Authentication.Login.IAccounts>();
        var userId = (await accounts.Register(new("testgoogle", "unused", "Test Player", "Kochi", "+919999900000")))!.Value;
        _validator.User = googleUser;
        _provisioner.Result = new GoogleLoginResult(
            userId,
            "Test Player",
            googleUser.Email,
            "PLAYER",
            AccountStatus.Active,
            IsNewUser: true);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/google",
            new GoogleLoginRequest { IdToken = "valid-token" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("accessToken", await response.Content.ReadAsStringAsync());
        Assert.Equal(2, response.Headers.GetValues("Set-Cookie").Count());
        var body = await response.Content.ReadFromJsonAsync<BookNPlay.Application.Features.Authentication.Login.Profile>();
        Assert.NotNull(body);
        Assert.Equal(userId, body.UserId);
        Assert.Equal("Test Player", body.FullName);
        Assert.Equal("PLAYER", body.RoleCode);
        Assert.False(body.IsNewUser);
        Assert.Equal("valid-token", _validator.LastToken);
        Assert.Equal(googleUser, _provisioner.LastUser);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static GoogleUserInfo CreateGoogleUser()
    {
        return new GoogleUserInfo(
            "google-subject-1",
            "player@example.com",
            EmailVerified: true,
            Name: "Test Player",
            PictureUrl: "https://example.com/avatar.png");
    }

    private sealed record MessageResponse(string? Message);
    private sealed record LinkRequiredResponse(string? Code, string? ChallengeId, string? Message);
}
