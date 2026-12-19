using System.Net;
using System.Net.Http.Json;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using BookNPlay.IntegrationTests.Fakes;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Otp;

[Collection(IntegrationCollection.Name)]
public sealed class OtpRateLimitTests : IDisposable
{
    private readonly TestApiFactory _factory;

    public OtpRateLimitTests(IntegrationTestFixture fixture)
    {
        _factory = fixture.CreateFactory(services =>
        {
            services.RemoveAll<IOtpService>();
            services.AddSingleton<IOtpService>(new StubOtpService());
        });
    }

    [Fact]
    public async Task SendOtp_AfterPermitLimit_ReturnsTooManyRequests()
    {
        var client = _factory.CreateClient();
        var request = new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification);

        for (var requestNumber = 1; requestNumber <= 10; requestNumber++)
        {
            var response = await client.PostAsJsonAsync("/api/Otp/send", request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var rejectedResponse = await client.PostAsJsonAsync("/api/Otp/send", request);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejectedResponse.StatusCode);
    }

    [Fact]
    public async Task RegistrationLimit_DoesNotConsumeOtpPermits()
    {
        using var client = _factory.CreateClient();
        var invalidRegistration = new
        {
            username = "ab",
            password = "short",
            fullName = " ",
            city = "K",
            phoneNumber = "12345"
        };

        for (var requestNumber = 1; requestNumber <= 10; requestNumber++)
        {
            using var response = await client.PostAsJsonAsync("/api/auth/register", invalidRegistration);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        using var rejected = await client.PostAsJsonAsync("/api/auth/register", invalidRegistration);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Contains("registration or sign-in", await rejected.Content.ReadAsStringAsync());

        using var otp = await client.PostAsJsonAsync(
            "/api/Otp/send", new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification));
        Assert.Equal(HttpStatusCode.OK, otp.StatusCode);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }
}
