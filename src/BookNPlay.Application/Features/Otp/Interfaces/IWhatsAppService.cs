

namespace BookNPlay.Application.Features.Otp.Interfaces
{
    public interface IWhatsAppService
    {
        Task SendOtpMessageAsync(string phoneNumber,string otp,CancellationToken cancellationToken = default);
    }
}
