namespace BookNPlay.Application.Features.Otp.Exceptions;

public sealed class OtpDeliveryException : Exception
{
    public OtpDeliveryException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
