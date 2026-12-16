using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BookNplay.Infrastructure.Features.Otp.WhatsApp
{
    public sealed class WhatsAppService : IWhatsAppService
    {
        private readonly HttpClient _httpClient;
        private readonly WhatsAppSettings _settings;

        public WhatsAppService(
            HttpClient httpClient,
            IOptions<WhatsAppSettings> settings)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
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
                var error = await response.Content.ReadAsStringAsync(
                    cancellationToken);

                throw new HttpRequestException(
                    $"WhatsApp API failed: {error}",
                    null,
                    response.StatusCode);
            }
        }
    }
}
