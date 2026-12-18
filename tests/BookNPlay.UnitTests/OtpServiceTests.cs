using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Application.Features.Otp.Services;
using BookNPlay.Domain.Enums.Identity;
using Microsoft.Extensions.Options;
using Moq;

namespace BookNPlay.UnitTests.Otp;

public class OtpServiceTests
{
    private readonly Mock<IOtpStore> _store = new();
    private readonly Mock<IWhatsAppService> _whatsApp = new();

    private OtpService CreateSut() => new(
        _store.Object,
        _whatsApp.Object,
        Options.Create(new OtpSettings { Length = 6, ExpiryInMinutes = 5, HashingKey = "unit-test-hashing-key" }));

    [Fact]
    public async Task SendOtp_BlankPhone_ReturnsFailure_AndSendsNothing()
    {
        var result = await CreateSut().SendOtpAsync(new SendOtpRequest("  ", OtpPurpose.PhoneVerification));

        Assert.False(result.Success);
        _whatsApp.Verify(w => w.SendOtpMessageAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendThenVerify_WithCorrectOtp_Succeeds_AndDeletesOtp()
    {
        var stored = new Dictionary<string, string>();
        string? sentOtp = null;

        // The service now stores both the OTP hash and a cooldown marker, so keep every key.
        _store.Setup(s => s.StoreOtpAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
              .Callback<string, string, TimeSpan, CancellationToken>((key, value, _, _) => stored[key] = value)
              .ReturnsAsync(true);
        _whatsApp.Setup(w => w.SendOtpMessageAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                 .Callback<string, string, CancellationToken>((_, otp, _) => sentOtp = otp)
                 .Returns(Task.CompletedTask);
        _store.Setup(s => s.GetOtpHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync((string key, CancellationToken _) => stored.GetValueOrDefault(key));

        var sut = CreateSut();
        var send = await sut.SendOtpAsync(new SendOtpRequest("+919999999999", OtpPurpose.PhoneVerification));
        var verify = await sut.VerifyOtpAsync(new VerifyOtpRequest("+919999999999", sentOtp!, OtpPurpose.PhoneVerification));

        Assert.True(send.Success);
        Assert.True(verify.Success);
        _store.Verify(s => s.DeleteOtpAsync(
            It.Is<string>(k => stored.ContainsKey(k) && !k.Contains("cooldown")),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task VerifyOtp_NothingStored_ReturnsExpired()
    {
        _store.Setup(s => s.GetOtpHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync((string?)null);

        var result = await CreateSut().VerifyOtpAsync(
            new VerifyOtpRequest("+919999999999", "123456", OtpPurpose.PhoneVerification));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task VerifyOtp_WrongOtp_ReturnsFailure_AndKeepsOtp()
    {
        _store.Setup(s => s.GetOtpHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new string('0', 64)); // a valid hex hash that will not match

        var result = await CreateSut().VerifyOtpAsync(
            new VerifyOtpRequest("+919999999999", "123456", OtpPurpose.PhoneVerification));

        Assert.False(result.Success);
        _store.Verify(s => s.DeleteOtpAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendOtp_WhatsAppFails_DeletesStoredOtp_AndRethrows()
    {
        _store.Setup(s => s.StoreOtpAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(true);
        _whatsApp.Setup(w => w.SendOtpMessageAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                 .ThrowsAsync(new HttpRequestException("boom"));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            CreateSut().SendOtpAsync(new SendOtpRequest("+919999999999", OtpPurpose.PhoneVerification)));

        // Exactly one delete of the OTP itself (attempts and cooldown keys are deleted too, so filter them out).
        _store.Verify(s => s.DeleteOtpAsync(
            It.Is<string>(k => k.StartsWith("booknplay:otp:") && !k.Contains("cooldown") && !k.Contains("attempts")),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}