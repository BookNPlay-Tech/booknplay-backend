using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace BookNPlay.Application.Features.Otp.Services
{
    public sealed class OtpService : IOtpService
    {
        private readonly IOtpStore _otpStore;
        private readonly IWhatsAppService _whatsAppService;
        private readonly OtpSettings _settings;

        public OtpService(
            IOtpStore otpStore,
            IWhatsAppService whatsAppService,
            IOptions<OtpSettings> settings)
        {
            _otpStore = otpStore;
            _whatsAppService = whatsAppService;
            _settings = settings.Value;
        }

        public async Task<OtpResponse> SendOtpAsync(
            SendOtpRequest request,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.PhoneNumber))
                return new OtpResponse(false, "Phone number is required.");

            if (_settings.Length < 4 || _settings.Length > 9)
                throw new InvalidOperationException("OTP length must be between 4 and 9.");

            if (string.IsNullOrWhiteSpace(_settings.HashingKey))
                throw new InvalidOperationException("OTP hashing key is not configured.");

            var maxValue = (int)Math.Pow(10, _settings.Length);

            var otp = RandomNumberGenerator
                .GetInt32(0, maxValue)
                .ToString($"D{_settings.Length}");

            var key = GenerateRedisKey(request);

            var otpHash = HashOtp(otp);

            var expiry = TimeSpan.FromMinutes(_settings.ExpiryInMinutes);

            await _otpStore.StoreOtpAsync(
                key,
                otpHash,
                expiry,
                cancellationToken);

            try
            {
                await _whatsAppService.SendOtpMessageAsync(
                    request.PhoneNumber,
                    otp,
                    cancellationToken);

                return new OtpResponse(
                    true,
                    "OTP sent successfully.",
                    _settings.ExpiryInMinutes * 60);
            }
            catch
            {
                await _otpStore.DeleteOtpAsync(key, cancellationToken);
                throw;
            }
        }

        public async Task<OtpResponse> VerifyOtpAsync(
            VerifyOtpRequest request,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.PhoneNumber) ||
                string.IsNullOrWhiteSpace(request.Otp))
            {
                return new OtpResponse(false, "Phone number and OTP are required.");
            }

            var key = GenerateRedisKey(request);

            var storedHash = await _otpStore.GetOtpHashAsync(
                key,
                cancellationToken);

            if (storedHash is null)
                return new OtpResponse(false, "OTP expired or not found.");

            var submittedHash = HashOtp(request.Otp);

            var storedBytes = Convert.FromHexString(storedHash);
            var submittedBytes = Convert.FromHexString(submittedHash);

            if (!CryptographicOperations.FixedTimeEquals(
                    storedBytes,
                    submittedBytes))
            {
                return new OtpResponse(false, "Invalid OTP.");
            }

            await _otpStore.DeleteOtpAsync(key, cancellationToken);

            return new OtpResponse(true, "OTP verified successfully.");
        }

        private string GenerateRedisKey(
            SendOtpRequest request)
        {
            var identity = $"{request.PhoneNumber.Trim()}:" +
                           $"{request.Purpose}:" +
                           $"{request.ReferenceId ?? string.Empty}";

            var identityHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(identity)));

            return $"booknplay:otp:{identityHash}";
        }

        private string GenerateRedisKey(
            VerifyOtpRequest request)
        {
            var identity = $"{request.PhoneNumber.Trim()}:" +
                           $"{request.Purpose}:" +
                           $"{request.ReferenceId ?? string.Empty}";

            var identityHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(identity)));

            return $"booknplay:otp:{identityHash}";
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
