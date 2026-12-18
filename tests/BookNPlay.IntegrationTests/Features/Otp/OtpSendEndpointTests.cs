using System.Net;
using System.Net.Http.Json;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using BookNPlay.IntegrationTests.Fakes;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Otp;

[Collection(IntegrationCollection.Name)]
public sealed class OtpSendEndpointTests : IDisposable
{
    private readonly FakeWhatsAppService _whatsApp = new();
    private readonly TestApiFactory _factory;

    public OtpSendEndpointTests(IntegrationTestFixture fixture)
    {
        _factory = fixture.CreateFactory(services =>
        {
            services.RemoveAll<IOtpDeliveryService>();
            services.AddSingleton<IOtpDeliveryService>(_whatsApp);
        });
    }

    [Fact]
    public async Task SendOtp_InvalidPhone_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Otp/send",
            new SendOtpRequest("abc", OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.False(body!.Success);
        Assert.Equal("A valid phone number is required.", body.Message);
        Assert.Equal(0, _whatsApp.CallCount);
    }

    [Fact]
    public async Task SendOtp_ValidPhone_SendsOtp()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Otp/send",
            new SendOtpRequest("+91 98765-43210", OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.True(body!.Success);
        Assert.Equal(300, body.ExpiresInSeconds);
        Assert.Equal("919876543210", _whatsApp.LastPhoneNumber);
        Assert.Matches("^[0-9]{6}$", _whatsApp.LastOtp);
    }

    [Fact]
    public async Task SendOtp_WithinCooldown_ReturnsRetryAfter()
    {
        var client = _factory.CreateClient();
        var request = new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification);

        var first = await client.PostAsJsonAsync("/api/Otp/send", request);
        var second = await client.PostAsJsonAsync("/api/Otp/send", request);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        var body = await second.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.False(body!.Success);
        Assert.True(body.RetryAfterSeconds > 0);
        Assert.Equal(1, _whatsApp.CallCount);
    }

    [Fact]
    public async Task SendOtp_WhenWhatsAppFails_ReturnsBadGatewayWithSafeMessage()
    {
        _whatsApp.ExceptionToThrow = new OtpDeliveryException("delivery failed");
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Otp/send",
            new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.False(body!.Success);
        Assert.Equal(
            "Unable to send OTP right now. Please try again later.",
            body.Message);
        Assert.Equal(1, _whatsApp.CallCount);
        Assert.DoesNotContain("delivery failed", body.Message);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }
}
