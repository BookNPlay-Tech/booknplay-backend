using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookNplay.Infrastructure.Features.Otp.Mock;
using BookNplay.Infrastructure.Features.Otp.WhatsApp;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BookNPlay.IntegrationTests.Features.Otp;

[Collection(IntegrationCollection.Name)]
public sealed class OtpDeliveryProviderTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task MockMode_WithoutMetaCredentials_SendsGeneratedOtpToGateway()
    {
        var phoneNumber = $"+919{Random.Shared.Next(100_000_000, 1_000_000_000)}";
        using var gateway = new RecordingGatewayHandler();
        using var gatewayClient = new HttpClient(gateway)
        {
            BaseAddress = new Uri("http://gateway/")
        };
        using var factory = fixture.CreateFactory(
            services =>
            {
                services.RemoveAll<IOtpDeliveryService>();
                services.AddSingleton<IOtpDeliveryService>(new MockOtpDeliveryService(
                    gatewayClient,
                    NullLogger<MockOtpDeliveryService>.Instance));
            },
            otpDeliveryProvider: "Mock",
            includeWhatsAppCredentials: false);
        using var client = factory.CreateClient();
        Assert.IsType<MockOtpDeliveryService>(
            factory.Services.GetRequiredService<IOtpDeliveryService>());

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username = $"mock{Guid.NewGuid():N}",
            password = "A long test password",
            fullName = "Mock Player",
            city = "Kochi",
            phoneNumber
        });
        registration.EnsureSuccessStatusCode();
        Assert.False(registration.Headers.Contains("Set-Cookie"));
        var challengeId = (await registration.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("challengeId").GetString();

        using var sent = await client.PostAsJsonAsync(
            "/api/auth/otp/send", new { challengeId, phoneNumber });
        sent.EnsureSuccessStatusCode();
        var otp = gateway.LastOtp;
        Assert.Matches("^[0-9]{6}$", otp);
        Assert.Equal(phoneNumber.TrimStart('+'), gateway.LastPhoneNumber);
        Assert.DoesNotContain(otp!, await sent.Content.ReadAsStringAsync());
        Assert.False(sent.Headers.Contains("Set-Cookie"));

        var wrongOtp = otp == "000000" ? "111111" : "000000";
        using var wrong = await client.PostAsJsonAsync(
            "/api/auth/otp/verify", new { challengeId, phoneNumber, otp = wrongOtp });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        using var verified = await client.PostAsJsonAsync(
            "/api/auth/otp/verify", new { challengeId, phoneNumber, otp });
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        Assert.True(verified.Headers.Contains("Set-Cookie"));
        Assert.DoesNotContain(otp!, await verified.Content.ReadAsStringAsync());
    }

    [Fact]
    public void MockMode_ResolvesTheQrGatewayClient()
    {
        using var factory = fixture.CreateFactory(
            otpDeliveryProvider: "Mock",
            includeWhatsAppCredentials: false);
        using var client = factory.CreateClient();

        Assert.IsType<MockOtpDeliveryService>(
            factory.Services.GetRequiredService<IOtpDeliveryService>());
    }

    [Fact]
    public void DeliveryModeAlias_OverridesLegacyProvider()
    {
        using var factory = fixture.CreateFactory(
            otpDeliveryProvider: "WhatsApp",
            includeWhatsAppCredentials: false,
            otpDeliveryMode: "Mock");
        using var client = factory.CreateClient();

        Assert.IsType<MockOtpDeliveryService>(
            factory.Services.GetRequiredService<IOtpDeliveryService>());
    }

    [Fact]
    public void WhatsAppMode_ResolvesTheRealDeliveryProvider()
    {
        using var factory = fixture.CreateFactory();
        using var client = factory.CreateClient();

        Assert.IsType<WhatsAppService>(
            factory.Services.GetRequiredService<IOtpDeliveryService>());
    }

    [Fact]
    public void MockMode_InProduction_FailsDuringStartup()
    {
        using var factory = fixture.CreateFactory(
            environment: "Production",
            otpDeliveryProvider: "Mock",
            includeWhatsAppCredentials: false);

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("only available in Development", exception.Message);
    }

    [Fact]
    public void DeliveryModeAlias_MockInProduction_FailsDuringStartup()
    {
        using var factory = fixture.CreateFactory(
            environment: "Production",
            otpDeliveryProvider: "WhatsApp",
            otpDeliveryMode: "Mock");

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("only available in Development", exception.Message);
    }

    [Fact]
    public void WhatsAppMode_InProduction_StillResolvesMetaProvider()
    {
        using var factory = fixture.CreateFactory(environment: "Production");
        using var client = factory.CreateClient();

        Assert.IsType<WhatsAppService>(
            factory.Services.GetRequiredService<IOtpDeliveryService>());
    }

    [Fact]
    public void WhatsAppAlias_InProduction_OverridesLegacyMockProvider()
    {
        using var factory = fixture.CreateFactory(
            environment: "Production",
            otpDeliveryProvider: "Mock",
            otpDeliveryMode: "WhatsApp");
        using var client = factory.CreateClient();

        Assert.IsType<WhatsAppService>(
            factory.Services.GetRequiredService<IOtpDeliveryService>());
    }

    [Fact]
    public void UnknownProvider_FailsDuringStartup()
    {
        using var factory = fixture.CreateFactory(
            otpDeliveryProvider: "Unknown",
            includeWhatsAppCredentials: false);

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("Unsupported OTP delivery provider", exception.Message);
    }

    [Fact]
    public void WhatsAppMode_WithoutCredentials_FailsDuringStartup()
    {
        using var factory = fixture.CreateFactory(
            otpDeliveryProvider: "WhatsApp",
            includeWhatsAppCredentials: false);

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    private sealed class RecordingGatewayHandler : HttpMessageHandler
    {
        public string? LastOtp { get; private set; }
        public string? LastPhoneNumber { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.Equal("/send", request.RequestUri?.AbsolutePath);
            using var body = await request.Content!.ReadFromJsonAsync<JsonDocument>(cancellationToken);
            LastOtp = body!.RootElement.GetProperty("otp").GetString();
            LastPhoneNumber = body.RootElement.GetProperty("phoneNumber").GetString();
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }
    }
}
