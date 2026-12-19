using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BookNPlay.Application.Features.Authentication.Login;
using StackExchange.Redis;

namespace BookNPlay.Infrastructure.Features.Authentication.Login;

public sealed class RedisLoginChallenges(IConnectionMultiplexer redis) : ILoginChallenges
{
    private readonly IDatabase _db = redis.GetDatabase();
    private const string Prefix = "booknplay:login:";
    private static string RandomId() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public async Task<string> Start(string phone, Guid? userId, Registration? registration)
    {
        var id = RandomId();
        // The internal OTP reference must never be usable through the generic OTP controller.
        var challenge = new LoginChallenge(phone, userId, registration, RandomId());
        await _db.StringSetAsync(Prefix + id, JsonSerializer.Serialize(challenge), TimeSpan.FromMinutes(10));
        return id;
    }

    public async Task<LoginChallenge?> Read(string id)
    {
        var data = await _db.StringGetAsync(Prefix + id);
        return data.IsNull ? null : JsonSerializer.Deserialize<LoginChallenge>(data.ToString());
    }

    public Task<bool> Consume(string id) => _db.KeyDeleteAsync(Prefix + id);

    private static string SendKey(string phone) =>
        Prefix + "send:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(phone)));

    public async Task<string?> ReserveSend(string phone, int cooldown)
    {
        var reservation = RandomId();
        return await _db.LockTakeAsync(
            SendKey(phone), reservation, TimeSpan.FromSeconds(Math.Max(1, cooldown)))
            ? reservation
            : null;
    }

    public Task<bool> ReleaseSend(string phone, string reservation) =>
        _db.LockReleaseAsync(SendKey(phone), reservation);

    public async Task<bool> AllowAttempt(string id, int limit)
    {
        var attempts = await _db.ScriptEvaluateAsync("""
            local n = redis.call('INCR', KEYS[1])
            if n == 1 then redis.call('EXPIRE', KEYS[1], 600) end
            return n
            """, [Prefix + "attempt:" + id]);
        return (long)attempts <= limit;
    }
}
