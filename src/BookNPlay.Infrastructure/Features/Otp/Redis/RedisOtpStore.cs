using BookNPlay.Application.Features.Otp.Interfaces;
using StackExchange.Redis;

namespace BookNplay.Infrastructure.Features.Otp.Redis
{
    public sealed class RedisOtpStore : IOtpStore
    {
        private readonly IDatabase _database;

        public RedisOtpStore(IConnectionMultiplexer redis)
        {
            _database = redis.GetDatabase();
        }

        public async Task<bool> StoreOtpAsync(
            string key,
            string value,
            TimeSpan expiry,
            CancellationToken cancellationToken = default)
        {
            return await _database.StringSetAsync(key, value, expiry);
        }

        public async Task<string?> GetOtpHashAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            RedisValue value = await _database.StringGetAsync(key);

            return value.HasValue
                ? value.ToString()
                : null;
        }

        public async Task<TimeSpan?> GetTimeToLiveAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            return await _database.KeyTimeToLiveAsync(key);
        }

        public async Task<long> GetAttemptCountAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            RedisValue value = await _database.StringGetAsync(key);

            return value.HasValue && long.TryParse(value.ToString(), out var count)
                ? count
                : 0;
        }

        public async Task<long> IncrementAttemptCountAsync(
            string key,
            TimeSpan expiry,
            CancellationToken cancellationToken = default)
        {
            var count = await _database.StringIncrementAsync(key);

            if (count == 1 || await _database.KeyTimeToLiveAsync(key) is null)
            {
                await _database.KeyExpireAsync(key, expiry);
            }

            return count;
        }

        public async Task DeleteOtpAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            await _database.KeyDeleteAsync(key);
        }
    }
}
