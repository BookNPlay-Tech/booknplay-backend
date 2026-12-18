using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNPlay.Application.Features.Otp.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BookNplay.Infrastructure.Features.Otp.WhatsApp
{
    public sealed class WhatsAppService : IOtpDeliveryService
    {
        private readonly HttpClient _httpClient;
        private readonly WhatsAppSettings _settings;
        private readonly ILogger<WhatsAppService> _logger;

        public WhatsAppService(
            HttpClient httpClient,
            IOptions<WhatsAppSettings> settings,
            ILogger<WhatsAppService> logger)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task SendOtpMessageAsync(
            string phoneNumber,
            string otp,
            CancellationToken cancellationToken = default)
        {
            var apiVersion = _settings.ApiVersion.Trim('/');
            var phoneNumberId = _settings.PhoneNumberId;

            var endpoint =
                $"{apiVersion}/{phoneNumberId}/messages";

            var recipient = new string(
                phoneNumber.Where(char.IsDigit).ToArray());

            var requestBody = new
            {
                messaging_product = "whatsapp",
                recipient_type = "individual",
                to = recipient,
                type = "template",
                template = new
                {
                    name = _settings.TemplateName,
                    language = new
                    {
                        code = _settings.LanguageCode
                    },
                    components = new object[]
                    {
                    new
                    {
                        type = "body",
                        parameters = new[]
                        {
                            new
                            {
                                type = "text",
                                text = otp
                            }
                        }
                    },
                    new
                    {
                        type = "button",
                        sub_type = "url",
                        index = "0",
                        parameters = new[]
                        {
                            new
                            {
                                type = "text",
                                text = otp
                            }
                        }
                    }
                    }
                }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                endpoint);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    _settings.AccessToken);

            request.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(
                    cancellationToken);

                LogWhatsAppError(response.StatusCode, errorBody);

                throw new OtpDeliveryException(
                    "Unable to deliver OTP message.",
                    new HttpRequestException(
                        $"WhatsApp API returned {(int)response.StatusCode} ({response.StatusCode}).",
                        null,
                        response.StatusCode));
            }
        }

        private void LogWhatsAppError(
            HttpStatusCode statusCode,
            string errorBody)
        {
            int? errorCode = null;
            string? errorType = null;
            string? errorMessage = null;
            string? traceId = null;

            try
            {
                using var document = JsonDocument.Parse(errorBody);

                if (document.RootElement.TryGetProperty(
                        "error",
                        out var error)
                    && error.ValueKind == JsonValueKind.Object)
                {
                    if (error.TryGetProperty("code", out var code)
                        && code.TryGetInt32(out var parsedCode))
                    {
                        errorCode = parsedCode;
                    }

                    if (error.TryGetProperty("type", out var type))
                    {
                        errorType = type.GetString();
                    }

                    if (error.TryGetProperty("message", out var message))
                    {
                        errorMessage = message.GetString();
                    }

                    if (error.TryGetProperty("fbtrace_id", out var trace))
                    {
                        traceId = trace.GetString();
                    }
                }
            }
            catch (JsonException)
            {
                _logger.LogWarning(
                    "WhatsApp API returned a non-JSON error response.");
            }

            _logger.LogError(
                "WhatsApp API request failed with status {StatusCode}. " +
                "ErrorCode: {ErrorCode}, ErrorType: {ErrorType}, " +
                "Message: {ErrorMessage}, TraceId: {TraceId}",
                (int)statusCode,
                errorCode,
                errorType,
                errorMessage,
                traceId);
        }
    }
}
