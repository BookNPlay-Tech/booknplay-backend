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

    public void Dispose()
    {
        _factory.Dispose();
    }
}
