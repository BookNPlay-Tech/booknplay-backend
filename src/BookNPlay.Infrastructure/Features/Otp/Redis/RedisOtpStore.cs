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

        public async Task<bool> StoreOtpAsync(string key,string otpHash,TimeSpan expiry, CancellationToken cancellationToken = default)
        {
            return await _database.StringSetAsync(key,otpHash,expiry);
        }

        public async Task<string?> GetOtpHashAsync(string key,CancellationToken cancellationToken = default)
        {
            RedisValue value = await _database.StringGetAsync(key);

            return value.HasValue
                ? value.ToString()
                : null;
        }

        public async Task DeleteOtpAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            await _database.KeyDeleteAsync(key);
        }
    }
}
