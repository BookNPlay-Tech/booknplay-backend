namespace BookNPlay.Application.Features.Otp.Interfaces;

public interface IOtpDeliveryService
{
    Task SendOtpMessageAsync(
        string phoneNumber,
        string otp,
        CancellationToken cancellationToken = default);
}
