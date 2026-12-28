using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Application.Features.Otp.Services;
using BookNPlay.Domain.Enums.Identity;
using Microsoft.Extensions.Options;
using Xunit;

namespace BookNPlay.UnitTests.Features.Otp;

public sealed class OtpServiceTests
{
    [Fact]
    public async Task SendOtpAsync_ThenVerifyOtp_Succeeds()
    {
        var store = new FakeOtpStore();
        var whatsApp = new FakeWhatsAppService();
        var service = CreateService(store, whatsApp);

        var sendResult = await service.SendOtpAsync(
            new SendOtpRequest("+91 98765-43210", OtpPurpose.PhoneVerification));

        Assert.True(sendResult.Success);
        Assert.Equal("919876543210", whatsApp.LastPhoneNumber);
        Assert.NotNull(whatsApp.LastOtp);
        Assert.Contains(store.Values, entry =>
            entry.Key.StartsWith("booknplay:otp:") &&
            !entry.Key.StartsWith("booknplay:otp:cooldown:") &&
            entry.Value.Value.Length == 64 &&
            entry.Value.Value != whatsApp.LastOtp);

        var verifyResult = await service.VerifyOtpAsync(
            new VerifyOtpRequest(
                "919876543210",
                whatsApp.LastOtp!,
                OtpPurpose.PhoneVerification));

        Assert.True(verifyResult.Success);
        Assert.Empty(store.Values);
    }

    [Fact]
    public async Task SendOtpAsync_WithinCooldown_ReturnsRetryAfter()
    {
        var store = new FakeOtpStore();
        var whatsApp = new FakeWhatsAppService();
        var service = CreateService(store, whatsApp);

        var first = await service.SendOtpAsync(
            new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification));

        var second = await service.SendOtpAsync(
            new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification));

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.NotNull(second.RetryAfterSeconds);
        Assert.True(second.RetryAfterSeconds > 0);
    }

    [Fact]
    public async Task VerifyOtpAsync_InvalidAttempts_BlocksAfterLimit()
    {
        var store = new FakeOtpStore();
        var whatsApp = new FakeWhatsAppService();
        var service = CreateService(store, whatsApp);

        await service.SendOtpAsync(
            new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification));

        var wrongOtp = whatsApp.LastOtp == "000000" ? "111111" : "000000";

        var first = await service.VerifyOtpAsync(
            new VerifyOtpRequest(
                "9876543210",
                wrongOtp,
                OtpPurpose.PhoneVerification));

        var second = await service.VerifyOtpAsync(
            new VerifyOtpRequest(
                "9876543210",
                wrongOtp,
                OtpPurpose.PhoneVerification));

        var third = await service.VerifyOtpAsync(
            new VerifyOtpRequest(
                "9876543210",
                wrongOtp,
                OtpPurpose.PhoneVerification));

        var afterLimit = await service.VerifyOtpAsync(
            new VerifyOtpRequest(
                "9876543210",
                whatsApp.LastOtp!,
                OtpPurpose.PhoneVerification));

        Assert.False(first.Success);
        Assert.Equal("Invalid OTP.", first.Message);
        Assert.False(second.Success);
        Assert.Equal("Invalid OTP.", second.Message);
        Assert.False(third.Success);
        Assert.Equal("Too many failed attempts. Request a new OTP.", third.Message);
        Assert.False(afterLimit.Success);
        Assert.Equal("Too many failed attempts. Request a new OTP.", afterLimit.Message);
    }

    [Fact]
    public async Task SendOtpAsync_InvalidPhoneNumber_ReturnsFailure()
    {
        var store = new FakeOtpStore();
        var whatsApp = new FakeWhatsAppService();
        var service = CreateService(store, whatsApp);

        var result = await service.SendOtpAsync(
            new SendOtpRequest("abc", OtpPurpose.PhoneVerification));

        Assert.False(result.Success);
        Assert.Empty(store.Values);
        Assert.Null(whatsApp.LastOtp);
    }

    [Fact]
    public async Task SendOtpAsync_InvalidPurpose_ReturnsFailure()
    {
        var store = new FakeOtpStore();
        var whatsApp = new FakeWhatsAppService();
        var service = CreateService(store, whatsApp);

        var result = await service.SendOtpAsync(
            new SendOtpRequest("9876543210", (OtpPurpose)999));

        Assert.False(result.Success);
        Assert.Equal("Invalid OTP purpose.", result.Message);
        Assert.Empty(store.Values);
        Assert.Null(whatsApp.LastOtp);
    }

    [Fact]
    public async Task SendOtpAsync_WhenDeliveryFails_ClearsOtpAndCooldown()
    {
        var store = new FakeOtpStore();
        var whatsApp = new FakeWhatsAppService
        {
            ExceptionToThrow = new OtpDeliveryException("delivery failed")
        };
        var service = CreateService(store, whatsApp);

        await Assert.ThrowsAsync<OtpDeliveryException>(() =>
            service.SendOtpAsync(
                new SendOtpRequest("9876543210", OtpPurpose.PhoneVerification)));

        Assert.Empty(store.Values);
    }

    [Fact]
    public async Task VerifyOtpAsync_MissingOtp_ReturnsFailure()
    {
        var store = new FakeOtpStore();
        var whatsApp = new FakeWhatsAppService();
        var service = CreateService(store, whatsApp);

        var result = await service.VerifyOtpAsync(
            new VerifyOtpRequest(
                "9876543210",
                " ",
                OtpPurpose.PhoneVerification));

        Assert.False(result.Success);
        Assert.Equal("Phone number and OTP are required.", result.Message);
    }

    private static OtpService CreateService(
        FakeOtpStore store,
        FakeWhatsAppService whatsApp)
    {
        var settings = new OtpSettings
        {
            Length = 6,
            ExpiryInMinutes = 5,
            ResendCooldownInSeconds = 60,
            MaxVerificationAttempts = 3,
            HashingKey = new string('k', 32)
        };

        return new OtpService(
            store,
            whatsApp,
            Options.Create(settings));
    }

    private sealed class FakeOtpStore : IOtpStore
    {
        public Dictionary<string, (string Value, DateTimeOffset ExpiresAt)> Values { get; } = [];

        public Task<bool> StoreOtpAsync(
            string key,
            string value,
            TimeSpan expiry,
            CancellationToken cancellationToken = default)
        {
            Values[key] = (value, DateTimeOffset.UtcNow.Add(expiry));
            return Task.FromResult(true);
        }

        public Task<string?> GetOtpHashAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Values.TryGetValue(key, out var entry)
                    ? entry.Value
                    : null);
        }

        public Task<TimeSpan?> GetTimeToLiveAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            if (!Values.TryGetValue(key, out var entry))
                return Task.FromResult<TimeSpan?>(null);

            var remaining = entry.ExpiresAt - DateTimeOffset.UtcNow;

            return Task.FromResult<TimeSpan?>(
                remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
        }

        public Task<long> GetAttemptCountAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            if (!Values.TryGetValue(key, out var entry))
                return Task.FromResult(0L);

            return Task.FromResult(
                long.TryParse(entry.Value, out var count) ? count : 0L);
        }

        public Task<long> IncrementAttemptCountAsync(
            string key,
            TimeSpan expiry,
            CancellationToken cancellationToken = default)
        {
            var current = Values.TryGetValue(key, out var entry)
                && long.TryParse(entry.Value, out var count)
                    ? count
                    : 0L;

            current++;

            Values[key] = (current.ToString(), DateTimeOffset.UtcNow.Add(expiry));

            return Task.FromResult(current);
        }

        public Task DeleteOtpAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            Values.Remove(key);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeWhatsAppService : IOtpDeliveryService
    {
        public string? LastPhoneNumber { get; private set; }
        public string? LastOtp { get; private set; }
        public Exception? ExceptionToThrow { get; init; }

        public Task SendOtpMessageAsync(
            string phoneNumber,
            string otp,
            CancellationToken cancellationToken = default)
        {
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            LastPhoneNumber = phoneNumber;
            LastOtp = otp;
            return Task.CompletedTask;
        }
    }
}
