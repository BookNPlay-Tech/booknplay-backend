using BookNplay.Infrastructure.Features.Otp.Redis;
using BookNPlay.IntegrationTests.Fixtures;
using StackExchange.Redis;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Otp;

[Collection(IntegrationCollection.Name)]
public sealed class RedisOtpStoreTests : IDisposable
{
    private readonly IConnectionMultiplexer _redis;
    private readonly RedisOtpStore _store;

    public RedisOtpStoreTests(IntegrationTestFixture fixture)
    {
        _redis = ConnectionMultiplexer.Connect(fixture.RedisConnectionString);
        _store = new RedisOtpStore(_redis);
    }

    [Fact]
    public async Task StoreGetAndDelete_RoundTripsWithTtl()
    {
        var key = $"booknplay:otp:test:{Guid.NewGuid():N}";

        var stored = await _store.StoreOtpAsync(
            key,
            "hash-value",
            TimeSpan.FromMinutes(1));

        Assert.True(stored);
        Assert.Equal("hash-value", await _store.GetOtpHashAsync(key));

        var ttl = await _store.GetTimeToLiveAsync(key);
        Assert.NotNull(ttl);
        Assert.True(ttl > TimeSpan.Zero);

        await _store.DeleteOtpAsync(key);

        Assert.Null(await _store.GetOtpHashAsync(key));
    }

    [Fact]
    public async Task IncrementAttemptCount_TracksCountAndExpiry()
    {
        var key = $"booknplay:otp:attempts:test:{Guid.NewGuid():N}";

        var first = await _store.IncrementAttemptCountAsync(
            key,
            TimeSpan.FromMinutes(1));
        var second = await _store.IncrementAttemptCountAsync(
            key,
            TimeSpan.FromMinutes(1));

        Assert.Equal(1, first);
        Assert.Equal(2, second);
        Assert.Equal(2, await _store.GetAttemptCountAsync(key));

        var ttl = await _store.GetTimeToLiveAsync(key);
        Assert.NotNull(ttl);
        Assert.True(ttl > TimeSpan.Zero);
    }

    public void Dispose()
    {
        _redis.Dispose();
    }
}
