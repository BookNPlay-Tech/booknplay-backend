using System.Net;
using BookNplay.Infrastructure.Features.Otp.Mock;
using BookNPlay.Application.Features.Otp.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;

namespace BookNPlay.UnitTests.Features.Otp;

public sealed class MockOtpDeliveryServiceTests
{
    private const string Recipient = "919876543210";

    [Fact]
    public async Task InvalidRecipient_IsRejectedBeforeGatewayCall()
    {
        var handler = new RecordingHandler(HttpStatusCode.NoContent);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://gateway/") };
        var delivery = CreateDelivery(client);

        await Assert.ThrowsAsync<OtpDeliveryException>(() =>
            delivery.SendOtpMessageAsync("639519220756", "081635"));

        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task DisconnectedGateway_FailsWithoutExposingOtp()
    {
        var handler = new RecordingHandler(HttpStatusCode.ServiceUnavailable);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://gateway/") };
        var delivery = CreateDelivery(client);

        var error = await Assert.ThrowsAsync<OtpDeliveryException>(() =>
            delivery.SendOtpMessageAsync(Recipient, "081635"));

        Assert.Equal(1, handler.CallCount);
        Assert.DoesNotContain("081635", error.Message);
    }

    private static MockOtpDeliveryService CreateDelivery(HttpClient client) => new(
        client,
        NullLogger<MockOtpDeliveryService>.Instance);

    private sealed class RecordingHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(new HttpResponseMessage(statusCode));
        }
    }
}
