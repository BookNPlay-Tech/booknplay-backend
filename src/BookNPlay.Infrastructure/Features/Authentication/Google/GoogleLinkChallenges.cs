using System.Security.Cryptography;
using System.Text;

namespace BookNPlay.Infrastructure.Features.Authentication.Google;

internal static class GoogleLinkChallenges
{
    public const int ExpiryMinutes = 10;

    public static string CreateToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }

    public static string Hash(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
