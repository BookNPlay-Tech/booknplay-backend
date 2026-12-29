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
public sealed class OtpVerifyEndpointTests : IDisposable
{
    private readonly FakeWhatsAppService _whatsApp = new();
    private readonly TestApiFactory _factory;

    public OtpVerifyEndpointTests(IntegrationTestFixture fixture)
    {
        _factory = fixture.CreateFactory(services =>
        {
            services.RemoveAll<IOtpDeliveryService>();
            services.AddSingleton<IOtpDeliveryService>(_whatsApp);
        });
    }

    [Fact]
    public async Task VerifyOtp_ExpiredOrMissing_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Otp/verify",
            new VerifyOtpRequest(
                "919876543210",
                "123456",
                OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.False(body!.Success);
        Assert.Equal("OTP expired or not found.", body.Message);
    }

    [Fact]
    public async Task VerifyOtp_MissingOtp_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Otp/verify",
            new VerifyOtpRequest(
                "919876543210",
                " ",
                OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.Equal("Phone number and OTP are required.", body!.Message);
    }

    [Fact]
    public async Task VerifyOtp_ValidOtp_SucceedsAndConsumesOtp()
    {
        var client = _factory.CreateClient();
        const string phone = "919876543210";
        var sendResponse = await client.PostAsJsonAsync(
            "/api/Otp/send",
            new SendOtpRequest(phone, OtpPurpose.PhoneVerification));
        sendResponse.EnsureSuccessStatusCode();

        var verifyResponse = await client.PostAsJsonAsync(
            "/api/Otp/verify",
            new VerifyOtpRequest(phone, _whatsApp.LastOtp!, OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);
        var verified = await verifyResponse.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.True(verified!.Success);

        var secondVerifyResponse = await client.PostAsJsonAsync(
            "/api/Otp/verify",
            new VerifyOtpRequest(phone, _whatsApp.LastOtp!, OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.BadRequest, secondVerifyResponse.StatusCode);
        var secondBody = await secondVerifyResponse.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.Equal("OTP expired or not found.", secondBody!.Message);
    }

    [Fact]
    public async Task VerifyOtp_InvalidOtp_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();
        const string phone = "919876543211";
        var sendResponse = await client.PostAsJsonAsync(
            "/api/Otp/send",
            new SendOtpRequest(phone, OtpPurpose.PhoneVerification));
        sendResponse.EnsureSuccessStatusCode();
        var wrongOtp = _whatsApp.LastOtp == "000000" ? "111111" : "000000";

        var response = await client.PostAsJsonAsync(
            "/api/Otp/verify",
            new VerifyOtpRequest(phone, wrongOtp, OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.Equal("Invalid OTP.", body!.Message);
    }

    [Fact]
    public async Task VerifyOtp_RepeatedFailures_BlocksFurtherAttempts()
    {
        var client = _factory.CreateClient();
        const string phone = "919876543212";
        var sendResponse = await client.PostAsJsonAsync(
            "/api/Otp/send",
            new SendOtpRequest(phone, OtpPurpose.PhoneVerification));
        sendResponse.EnsureSuccessStatusCode();
        var wrongOtp = _whatsApp.LastOtp == "000000" ? "111111" : "000000";

        HttpResponseMessage? lastFailure = null;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            lastFailure = await client.PostAsJsonAsync(
                "/api/Otp/verify",
                new VerifyOtpRequest(phone, wrongOtp, OtpPurpose.PhoneVerification));
        }

        Assert.Equal(HttpStatusCode.BadRequest, lastFailure!.StatusCode);
        var blockedBody = await lastFailure.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.Equal(
            "Too many failed attempts. Request a new OTP.",
            blockedBody!.Message);

        var verifyAfterBlock = await client.PostAsJsonAsync(
            "/api/Otp/verify",
            new VerifyOtpRequest(phone, _whatsApp.LastOtp!, OtpPurpose.PhoneVerification));

        Assert.Equal(HttpStatusCode.BadRequest, verifyAfterBlock.StatusCode);
        var afterBlockBody = await verifyAfterBlock.Content.ReadFromJsonAsync<OtpResponse>();
        Assert.Equal(
            "Too many failed attempts. Request a new OTP.",
            afterBlockBody!.Message);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }
}
