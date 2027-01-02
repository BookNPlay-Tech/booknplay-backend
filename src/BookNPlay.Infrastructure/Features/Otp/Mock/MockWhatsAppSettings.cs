namespace BookNplay.Infrastructure.Features.Otp.Mock;

public sealed class MockWhatsAppSettings
{
    public string SocketPath { get; set; } = "/run/booknplay-otp/gateway.sock";
}
