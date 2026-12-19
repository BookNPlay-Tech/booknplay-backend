using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Infrastructure.Features.Authentication.Login;
using BookNPlay.IntegrationTests.Fakes;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StackExchange.Redis;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class LoginOtpCooldownTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task FailedDelivery_AllowsImmediateRetry_ButSuccessfulDeliveryKeepsCooldown()
    {
        var delivery = new FakeWhatsAppService
        {
            ExceptionToThrow = new OtpDeliveryException("Recipient not allowed")
        };
        using var factory = fixture.CreateFactory(services =>
        {
            services.RemoveAll<IOtpDeliveryService>();
            services.AddSingleton<IOtpDeliveryService>(delivery);
        });
        using var client = factory.CreateClient();
        const string phoneNumber = "+919876541299";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username = $"retry{Guid.NewGuid():N}",
            password = "A long test password",
            fullName = "Retry Player",
            city = "Kochi",
            phoneNumber
        });
        registration.EnsureSuccessStatusCode();
        var challengeId = (await registration.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("challengeId").GetString();
        var request = new { challengeId, phoneNumber };

        using var failed = await client.PostAsJsonAsync("/api/auth/otp/send", request);
        Assert.Equal(HttpStatusCode.BadGateway, failed.StatusCode);
        Assert.DoesNotContain("Recipient not allowed", await failed.Content.ReadAsStringAsync());

        delivery.ExceptionToThrow = null;
        using var sent = await client.PostAsJsonAsync("/api/auth/otp/send", request);
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        Assert.NotNull(delivery.LastOtp);

        using var cooldown = await client.PostAsJsonAsync("/api/auth/otp/send", request);
        Assert.Equal(HttpStatusCode.TooManyRequests, cooldown.StatusCode);
        Assert.Equal(2, delivery.CallCount);
    }

    [Fact]
    public async Task ReleaseSend_OnlyReleasesTheMatchingReservation()
    {
        using var redis = await ConnectionMultiplexer.ConnectAsync(fixture.RedisConnectionString);
        var challenges = new RedisLoginChallenges(redis);
        var phone = $"cooldown-{Guid.NewGuid():N}";

        var reservation = await challenges.ReserveSend(phone, 60);
        Assert.NotNull(reservation);
        Assert.Null(await challenges.ReserveSend(phone, 60));
        Assert.False(await challenges.ReleaseSend(phone, "another-reservation"));
        Assert.Null(await challenges.ReserveSend(phone, 60));

        Assert.True(await challenges.ReleaseSend(phone, reservation!));
        var next = await challenges.ReserveSend(phone, 60);
        Assert.NotNull(next);
        Assert.False(await challenges.ReleaseSend(phone, reservation!));
        Assert.Null(await challenges.ReserveSend(phone, 60));
        Assert.True(await challenges.ReleaseSend(phone, next!));
    }
}
