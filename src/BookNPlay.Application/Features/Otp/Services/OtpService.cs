using System.Security.Cryptography;
using System.Text;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using Microsoft.Extensions.Options;

namespace BookNPlay.Application.Features.Otp.Services
{
    public sealed class OtpService : IOtpService
    {
        private readonly IOtpStore _otpStore;
        private readonly IOtpDeliveryService _deliveryService;
        private readonly OtpSettings _settings;

        public OtpService(
            IOtpStore otpStore,
            IOtpDeliveryService deliveryService,
            IOptions<OtpSettings> settings)
        {
            _otpStore = otpStore;
            _deliveryService = deliveryService;
            _settings = settings.Value;
        }

        public async Task<OtpResponse> SendOtpAsync(
            SendOtpRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateSettings();

            var phoneNumber = NormalizePhoneNumber(request.PhoneNumber);

            if (phoneNumber is null)
                return new OtpResponse(false, "A valid phone number is required.");

            if (!Enum.IsDefined(request.Purpose))
                return new OtpResponse(false, "Invalid OTP purpose.");

            var identityHash = GenerateIdentityHash(
                phoneNumber,
                request.Purpose,
                request.ReferenceId);

            var otpKey = $"booknplay:otp:{identityHash}";
            var cooldownKey = $"booknplay:otp:cooldown:{identityHash}";
            var attemptsKey = $"booknplay:otp:attempts:{identityHash}";

            var remainingCooldown = await _otpStore.GetTimeToLiveAsync(
                cooldownKey,
                cancellationToken);

            if (remainingCooldown is { } cooldown && cooldown > TimeSpan.Zero)
            {
                return new OtpResponse(
                    false,
                    "Please wait before requesting another OTP.",
                    RetryAfterSeconds: (int)Math.Ceiling(cooldown.TotalSeconds));
            }

            var otp = GenerateOtp();
            var otpHash = HashOtp(otp);
            var expiry = TimeSpan.FromMinutes(_settings.ExpiryInMinutes);

            var stored = await _otpStore.StoreOtpAsync(
                otpKey,
                otpHash,
                expiry,
                cancellationToken);

            if (!stored)
                throw new InvalidOperationException("Failed to store OTP.");

            await _otpStore.DeleteOtpAsync(attemptsKey, cancellationToken);

            if (_settings.ResendCooldownInSeconds > 0)
            {
                var cooldownStored = await _otpStore.StoreOtpAsync(
                    cooldownKey,
                    "1",
                    TimeSpan.FromSeconds(_settings.ResendCooldownInSeconds),
                    cancellationToken);

                if (!cooldownStored)
                {
                    await _otpStore.DeleteOtpAsync(otpKey, cancellationToken);
                    throw new InvalidOperationException(
                        "Failed to store OTP cooldown.");
                }
            }

            try
            {
                await _deliveryService.SendOtpMessageAsync(
                    phoneNumber,
                    otp,
                    cancellationToken);

                return new OtpResponse(
                    true,
                    "OTP sent successfully.",
                    _settings.ExpiryInMinutes * 60);
            }
            catch
            {
                await _otpStore.DeleteOtpAsync(otpKey, cancellationToken);
                await _otpStore.DeleteOtpAsync(cooldownKey, cancellationToken);
                throw;
            }
        }

        public async Task<OtpResponse> VerifyOtpAsync(
            VerifyOtpRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateSettings();

            var phoneNumber = NormalizePhoneNumber(request.PhoneNumber);

            if (phoneNumber is null || string.IsNullOrWhiteSpace(request.Otp))
            {
                return new OtpResponse(
                    false,
                    "Phone number and OTP are required.");
            }

            if (!Enum.IsDefined(request.Purpose))
                return new OtpResponse(false, "Invalid OTP purpose.");

            var identityHash = GenerateIdentityHash(
                phoneNumber,
                request.Purpose,
                request.ReferenceId);

            var otpKey = $"booknplay:otp:{identityHash}";
            var cooldownKey = $"booknplay:otp:cooldown:{identityHash}";
            var attemptsKey = $"booknplay:otp:attempts:{identityHash}";

            var attempts = await _otpStore.GetAttemptCountAsync(
                attemptsKey,
                cancellationToken);

            if (attempts >= _settings.MaxVerificationAttempts)
            {
                await _otpStore.DeleteOtpAsync(otpKey, cancellationToken);

                return new OtpResponse(
                    false,
                    "Too many failed attempts. Request a new OTP.");
            }

            var storedHash = await _otpStore.GetOtpHashAsync(
                otpKey,
                cancellationToken);

            if (storedHash is null)
                return new OtpResponse(false, "OTP expired or not found.");

            if (storedHash.Length != 64)
                return new OtpResponse(false, "OTP expired or not found.");

            var submittedHash = HashOtp(request.Otp.Trim());

            byte[] storedBytes;
            try
            {
                storedBytes = Convert.FromHexString(storedHash);
            }
            catch (FormatException)
            {
                return new OtpResponse(false, "OTP expired or not found.");
            }

            var submittedBytes = Convert.FromHexString(submittedHash);

            if (!CryptographicOperations.FixedTimeEquals(
                    storedBytes,
                    submittedBytes))
            {
                var failedAttempts = await _otpStore.IncrementAttemptCountAsync(
                    attemptsKey,
                    TimeSpan.FromMinutes(_settings.ExpiryInMinutes),
                    cancellationToken);

                if (failedAttempts >= _settings.MaxVerificationAttempts)
                {
                    await _otpStore.DeleteOtpAsync(otpKey, cancellationToken);

                    return new OtpResponse(
                        false,
                        "Too many failed attempts. Request a new OTP.");
                }

                return new OtpResponse(false, "Invalid OTP.");
            }

            await _otpStore.DeleteOtpAsync(otpKey, cancellationToken);
            await _otpStore.DeleteOtpAsync(attemptsKey, cancellationToken);
            await _otpStore.DeleteOtpAsync(cooldownKey, cancellationToken);

            return new OtpResponse(true, "OTP verified successfully.");
        }

        private void ValidateSettings()
        {
            if (_settings.Length < 4 || _settings.Length > 9)
                throw new InvalidOperationException(
                    "OTP length must be between 4 and 9.");

            if (_settings.ExpiryInMinutes <= 0)
                throw new InvalidOperationException(
                    "OTP expiry must be positive.");

            if (string.IsNullOrWhiteSpace(_settings.HashingKey))
                throw new InvalidOperationException(
                    "OTP hashing key is not configured.");

            if (_settings.MaxVerificationAttempts <= 0)
                throw new InvalidOperationException(
                    "OTP max verification attempts must be positive.");

            if (_settings.ResendCooldownInSeconds < 0)
                throw new InvalidOperationException(
                    "OTP resend cooldown cannot be negative.");
        }

        private string GenerateOtp()
        {
            var maxValue = (int)Math.Pow(10, _settings.Length);

            return RandomNumberGenerator
                .GetInt32(0, maxValue)
                .ToString($"D{_settings.Length}");
        }

        private static string? NormalizePhoneNumber(string? phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return null;

            var digits = new string(
                phoneNumber.Where(char.IsDigit).ToArray());

            return digits.Length is >= 8 and <= 15
                ? digits
                : null;
        }

        private static string GenerateIdentityHash(
            string phoneNumber,
            OtpPurpose purpose,
            string? referenceId)
        {
            var identity = $"{phoneNumber}:{purpose}:{referenceId?.Trim()}";

            return Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        }

        private string HashOtp(string otp)
        {
            var key = Encoding.UTF8.GetBytes(_settings.HashingKey);

            using var hmac = new HMACSHA256(key);

            return Convert.ToHexString(
                hmac.ComputeHash(Encoding.UTF8.GetBytes(otp)));
        }
    }
}
