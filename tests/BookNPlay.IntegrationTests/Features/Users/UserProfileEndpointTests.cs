
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BookNPlay.Application.Features.Authentication.Jwt.Models;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace BookNPlay.IntegrationTests.Features.Users;

[Collection(IntegrationCollection.Name)]
public sealed class UserProfileEndpointTests(IntegrationTestFixture fixture)
{
    private const string ProfileUrl = "/api/v1/users/profile";

    private async Task<(HttpClient Client, Guid UserId)> CreateAuthenticatedClientAsync(
        bool useSuccessfulOtpService = false)
    {
        var userId = Guid.NewGuid();

        var factory = fixture.CreateFactory(
            configureServices: useSuccessfulOtpService
                ? services =>
                {
                    services.RemoveAll<IOtpService>();
                    services.AddSingleton<IOtpService, SuccessfulOtpService>();
                }
                : null);

        var client = factory.CreateClient();

        await SeedUserAsync(userId);

        var tokenResponse = await client.PostAsJsonAsync(
            "/api/auth/dev-token",
            new
            {
                userId,
                roleCode = "PLAYER",
                email = $"profile-{userId:N}@example.com"
            });

        tokenResponse.EnsureSuccessStatusCode();

        var token = await tokenResponse.Content.ReadFromJsonAsync<AccessToken>();

        if (token is null || string.IsNullOrWhiteSpace(token.Token))
            throw new InvalidOperationException("Test access token was not generated.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token.Token);

        return (client, userId);
    }

    private async Task SeedUserAsync(Guid userId)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            INSERT INTO users
            (
                id,
                role_id,
                full_name,
                user_name,
                normalized_user_name,
                email,
                normalized_email,
                city
            )
            VALUES
            (
                @Id,
                (SELECT id FROM roles WHERE code = 'PLAYER'),
                @FullName,
                @UserName,
                @NormalizedUserName,
                @Email,
                @NormalizedEmail,
                @City
            );
            """;

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("Id", userId);
        command.Parameters.AddWithValue("FullName", "Profile Test User");
        command.Parameters.AddWithValue("UserName", $"profile_{userId:N}");
        command.Parameters.AddWithValue("NormalizedUserName", $"PROFILE_{userId:N}".ToUpperInvariant());
        command.Parameters.AddWithValue("Email", $"profile-{userId:N}@example.com");
        command.Parameters.AddWithValue("NormalizedEmail", $"PROFILE-{userId:N}@EXAMPLE.COM");
        command.Parameters.AddWithValue("City", "Abu Dhabi");

        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task GetProfile_WithoutToken_ReturnsUnauthorized()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ProfileUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProfile_WithValidToken_ReturnsUserProfile()
    {
        
        var (client, userId) = await CreateAuthenticatedClientAsync();
        using (client)
        {
            var authCheck = await client.GetAsync("/api/auth/me");
            var authBody = await authCheck.Content.ReadAsStringAsync();

            Console.WriteLine($"AUTH CHECK STATUS: {(int)authCheck.StatusCode}");
            Console.WriteLine($"AUTH CHECK BODY: {authBody}");

            var response = await client.GetAsync(ProfileUrl);
            var responseBody = await response.Content.ReadAsStringAsync();

            Console.WriteLine($"PROFILE STATUS: {(int)response.StatusCode}");
            Console.WriteLine($"PROFILE BODY: {responseBody}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var document = JsonDocument.Parse(responseBody);

            var profile = document.RootElement;

            Assert.Equal(userId, profile.GetProperty("id").GetGuid());
            Assert.Equal("Profile Test User", profile.GetProperty("fullName").GetString());
            Assert.Equal("Abu Dhabi", profile.GetProperty("city").GetString());
        }

    }

    [Fact]
    public async Task UpdateProfile_WithValidData_UpdatesUserProfile()
    {
        var (client, _) = await CreateAuthenticatedClientAsync();
        using (client)
        {
            var updateResponse = await client.PutAsJsonAsync(ProfileUrl, new
            {
                fullName = "Updated Profile User",
                userName = "updated_profile_user",
                city = "Dubai",
                dateOfBirth = "1998-05-20",
                bio = "Integration test profile",
                preferredLanguage = "en",
                preferredCity = "Dubai"
            });

            Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

            var getResponse = await client.GetAsync(ProfileUrl);

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            using var document = JsonDocument.Parse(
                await getResponse.Content.ReadAsStringAsync());

            var profile = document.RootElement;

            Assert.Equal("Updated Profile User", profile.GetProperty("fullName").GetString());
            Assert.Equal("updated_profile_user", profile.GetProperty("userName").GetString());
            Assert.Equal("Dubai", profile.GetProperty("city").GetString());
            Assert.Equal("Integration test profile", profile.GetProperty("bio").GetString());
            Assert.Equal("Dubai", profile.GetProperty("preferredCity").GetString());
        }
    }

    [Fact]
    public async Task UpdateProfile_WithEmptyFullName_ReturnsBadRequest()
    {
        var (client, _) = await CreateAuthenticatedClientAsync();
        using (client)
        {
            var response = await client.PutAsJsonAsync(ProfileUrl, new
            {
                fullName = "",
                userName = "valid_username",
                city = "Dubai",
                dateOfBirth = (string?)null,
                bio = "Test",
                preferredLanguage = "en",
                preferredCity = "Dubai"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task PhoneChange_WithSuccessfulOtp_UpdatesPhoneNumber()
    {
        var (client, _) = await CreateAuthenticatedClientAsync(
            useSuccessfulOtpService: true);

        using (client)
        {
            const string newPhoneNumber = "+971501234567";

            var sendResponse = await client.PostAsJsonAsync(
                $"{ProfileUrl}/phone/change",
                new { phoneNumber = newPhoneNumber });

            Assert.Equal(HttpStatusCode.OK, sendResponse.StatusCode);

            var verifyResponse = await client.PostAsJsonAsync(
                $"{ProfileUrl}/phone/change/verify",
                new
                {
                    phoneNumber = newPhoneNumber,
                    otp = "123456"
                });

            Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);

            var profileResponse = await client.GetAsync(ProfileUrl);

            Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);

            using var document = JsonDocument.Parse(
                await profileResponse.Content.ReadAsStringAsync());

            Assert.Equal(
                newPhoneNumber,
                document.RootElement.GetProperty("phoneNumber").GetString());
        }
    }

    private sealed class SuccessfulOtpService : IOtpService
    {
        public Task<OtpResponse> SendOtpAsync(
            SendOtpRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new OtpResponse(true, "OTP sent successfully.", 300));
        }

        public Task<OtpResponse> VerifyOtpAsync(
            VerifyOtpRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new OtpResponse(true, "OTP verified successfully."));
        }
    }
}
