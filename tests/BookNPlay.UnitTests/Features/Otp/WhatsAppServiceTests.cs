using System.Net;
using System.Text;
using System.Text.Json;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNplay.Infrastructure.Features.Otp.WhatsApp;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace BookNPlay.UnitTests.Features.Otp;

public sealed class WhatsAppServiceTests
{
    [Fact]
    public async Task SendOtpMessageAsync_SendsExpectedRequest()
    {
        var handler = new RecordingHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"messages\":[{\"id\":\"wamid\"}]}",
                    Encoding.UTF8,
                    "application/json")
            });
        var service = CreateService(handler);

        await service.SendOtpMessageAsync("+91 98765-43210", "123456");

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal(
            "https://graph.facebook.com/v23.0/123456789/messages",
            handler.LastRequest.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization?.Scheme);
        Assert.Equal("test-token", handler.LastRequest.Headers.Authorization?.Parameter);

        using var body = JsonDocument.Parse(handler.LastBody!);
        var root = body.RootElement;

        Assert.Equal("whatsapp", root.GetProperty("messaging_product").GetString());
        Assert.Equal("919876543210", root.GetProperty("to").GetString());
        Assert.Equal("template", root.GetProperty("type").GetString());

        var template = root.GetProperty("template");
        Assert.Equal("otp_template", template.GetProperty("name").GetString());
        Assert.Equal("en", template.GetProperty("language").GetProperty("code").GetString());

        var components = template.GetProperty("components");
        Assert.Equal(
            "123456",
            components[0].GetProperty("parameters")[0].GetProperty("text").GetString());
        Assert.Equal(
            "123456",
            components[1].GetProperty("parameters")[0].GetProperty("text").GetString());
    }

    [Fact]
    public async Task SendOtpMessageAsync_MetaAuthError_ThrowsSafeDeliveryException()
    {
        var handler = new RecordingHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(
                    "{\"error\":{\"message\":\"Authentication Error\",\"type\":\"OAuthException\",\"code\":190,\"fbtrace_id\":\"trace-1\"}}",
                    Encoding.UTF8,
                    "application/json")
            });
        var service = CreateService(handler);

        var exception = await Assert.ThrowsAsync<OtpDeliveryException>(() =>
            service.SendOtpMessageAsync("919876543210", "123456"));

        Assert.Equal("Unable to deliver OTP message.", exception.Message);
        Assert.DoesNotContain("test-token", exception.Message);
        Assert.DoesNotContain("Authentication Error", exception.Message);
        var httpException = Assert.IsType<HttpRequestException>(exception.InnerException);
        Assert.Equal(HttpStatusCode.BadRequest, httpException.StatusCode);
    }

    [Fact]
    public async Task SendOtpMessageAsync_NonJsonError_ThrowsSafeDeliveryException()
    {
        var handler = new RecordingHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("upstream unavailable", Encoding.UTF8, "text/plain")
            });
        var service = CreateService(handler);

        var exception = await Assert.ThrowsAsync<OtpDeliveryException>(() =>
            service.SendOtpMessageAsync("919876543210", "123456"));

        Assert.Equal("Unable to deliver OTP message.", exception.Message);
    }

    private static WhatsAppService CreateService(HttpMessageHandler handler)
    {
        var settings = new WhatsAppSettings
        {
            BaseUrl = "https://graph.facebook.com",
            ApiVersion = "v23.0",
            PhoneNumberId = "123456789",
            AccessToken = "test-token",
            TemplateName = "otp_template",
            LanguageCode = "en"
        };

        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://graph.facebook.com/")
        };

        return new WhatsAppService(
            httpClient,
            Options.Create(settings),
            NullLogger<WhatsAppService>.Instance);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return _responder(request);
        }
    }
}
