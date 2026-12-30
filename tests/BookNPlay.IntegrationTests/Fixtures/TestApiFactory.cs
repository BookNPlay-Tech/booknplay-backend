using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BookNPlay.IntegrationTests.Fixtures;

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    private const string TestJwtKey = "0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string TestOtpHashingKey = "0123456789abcdef0123456789abcdef0123456789abcdef";

    private readonly string _connectionString;
    private readonly string _redisConnectionString;
    private readonly string _environment;
    private readonly Action<IServiceCollection>? _configureServices;
    private readonly string _otpDeliveryProvider;
    private readonly bool _includeWhatsAppCredentials;
    private readonly string? _otpDeliveryMode;

    public TestApiFactory(
        string connectionString,
        string redisConnectionString,
        string environment = "Development",
        Action<IServiceCollection>? configureServices = null,
        string otpDeliveryProvider = "WhatsApp",
        bool includeWhatsAppCredentials = true,
        string? otpDeliveryMode = null)
    {
        _connectionString = connectionString;
        _redisConnectionString = redisConnectionString;
        _environment = environment;
        _configureServices = configureServices;
        _otpDeliveryProvider = otpDeliveryProvider;
        _includeWhatsAppCredentials = includeWhatsAppCredentials;
        _otpDeliveryMode = otpDeliveryMode;

        ApplyEnvironmentSettings();
    }

    private void ApplyEnvironmentSettings()
    {
        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings__DefaultConnection"] = _connectionString,
            ["Redis__ConnectionString"] = _redisConnectionString,
            ["Jwt__Issuer"] = "BookNPlay",
            ["Jwt__Audience"] = "BookNPlay.Client",
            ["Jwt__Key"] = TestJwtKey,
            ["Jwt__AccessTokenMinutes"] = "60",
            ["Otp__Length"] = "6",
            ["Otp__ExpiryInMinutes"] = "5",
            ["Otp__ResendCooldownInSeconds"] = "60",
            ["Otp__MaxVerificationAttempts"] = "5",
            ["Otp__HashingKey"] = TestOtpHashingKey,
            ["Otp__DeliveryMode"] = _otpDeliveryMode ?? "",
            ["OtpDelivery__Provider"] = _otpDeliveryProvider,
            ["WhatsApp__BaseUrl"] = "https://graph.facebook.com",
            ["WhatsApp__ApiVersion"] = "v23.0",
            ["WhatsApp__PhoneNumberId"] = _includeWhatsAppCredentials ? "123456789" : "",
            ["WhatsApp__AccessToken"] = _includeWhatsAppCredentials ? "test-token" : "",
            ["WhatsApp__TemplateName"] = _includeWhatsAppCredentials ? "otp_template" : "",
            ["WhatsApp__LanguageCode"] = "en",
            ["Google__ClientIds__0"] = "test-client-id",
            ["Cors__AllowedOrigins__0"] = "http://localhost:5173",
            ["Cors__AllowedOrigins__1"] = "http://127.0.0.1:5173",
            ["Cors__AllowedOrigins__2"] = "http://localhost:3000"
        };

        foreach (var setting in settings)
        {
            Environment.SetEnvironmentVariable(setting.Key, setting.Value);
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Auth:EnableDevToken", "true");
        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings:DefaultConnection"] = _connectionString,
            ["Redis:ConnectionString"] = _redisConnectionString,
            ["Jwt:Issuer"] = "BookNPlay",
            ["Jwt:Audience"] = "BookNPlay.Client",
            ["Jwt:Key"] = TestJwtKey,
            ["Jwt:AccessTokenMinutes"] = "60",
            ["Otp:Length"] = "6",
            ["Otp:ExpiryInMinutes"] = "5",
            ["Otp:ResendCooldownInSeconds"] = "60",
            ["Otp:MaxVerificationAttempts"] = "5",
            ["Otp:HashingKey"] = TestOtpHashingKey,
            ["Otp:DeliveryMode"] = _otpDeliveryMode ?? "",
            ["OtpDelivery:Provider"] = _otpDeliveryProvider,
            ["WhatsApp:BaseUrl"] = "https://graph.facebook.com",
            ["WhatsApp:ApiVersion"] = "v23.0",
            ["WhatsApp:PhoneNumberId"] = _includeWhatsAppCredentials ? "123456789" : "",
            ["WhatsApp:AccessToken"] = _includeWhatsAppCredentials ? "test-token" : "",
            ["WhatsApp:TemplateName"] = _includeWhatsAppCredentials ? "otp_template" : "",
            ["WhatsApp:LanguageCode"] = "en",
            ["Google:ClientIds:0"] = "test-client-id",
            ["Cors:AllowedOrigins:0"] = "http://localhost:5173",
            ["Cors:AllowedOrigins:1"] = "http://127.0.0.1:5173",
            ["Cors:AllowedOrigins:2"] = "http://localhost:3000"
        };

        builder.UseEnvironment(_environment);

        foreach (var setting in settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                settings.ToDictionary(
                    setting => setting.Key,
                    setting => (string?)setting.Value));
        });

        if (_configureServices is not null)
        {
            builder.ConfigureTestServices(_configureServices);
        }
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-BookNPlay", "1");
    }
}
