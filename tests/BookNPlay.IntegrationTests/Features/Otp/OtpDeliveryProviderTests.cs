using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookNplay.Infrastructure.Features.Otp.Mock;
using BookNplay.Infrastructure.Features.Otp.WhatsApp;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookNPlay.IntegrationTests.Features.Otp;

[Collection(IntegrationCollection.Name)]
public sealed class OtpDeliveryProviderTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task MockMode_WithoutWhatsAppCredentials_RequiresTheGeneratedOtp()
    {
        var logger = new CapturingOtpLogger();
        using var factory = fixture.CreateFactory(
            services => services.AddSingleton<ILogger<MockOtpDeliveryService>>(logger),
            otpDeliveryProvider: "Mock",
            includeWhatsAppCredentials: false);
        using var client = factory.CreateClient();
        Assert.IsType<MockOtpDeliveryService>(
            factory.Services.GetRequiredService<IOtpDeliveryService>());

        var phoneNumber = $"+919{Random.Shared.Next(100_000_000, 1_000_000_000)}";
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
        var otp = logger.LastOtp;
        Assert.Matches("^[0-9]{6}$", otp);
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

    private sealed class CapturingOtpLogger : ILogger<MockOtpDeliveryService>
    {
        public string? LastOtp { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (state is IEnumerable<KeyValuePair<string, object?>> properties)
            {
                LastOtp = properties.FirstOrDefault(property => property.Key == "Otp")
                    .Value?.ToString();
            }
        }
    }
}
