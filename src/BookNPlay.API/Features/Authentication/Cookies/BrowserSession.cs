using System.Security.Cryptography;
using System.Text;
using BookNPlay.Application.Features.Authentication.Jwt.Interfaces;
using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.Application.Features.Authentication.Sessions;

namespace BookNPlay.API.Features.Authentication.Cookies;

public sealed class BrowserSession(IHttpContextAccessor accessor, IWebHostEnvironment env,
    IJwtTokenService jwt, ISessionStore store, IAccounts accounts) : IBrowserSession
{
    public const string Access = "bnp_access";
    private const string RefreshName = "bnp_refresh";
    private HttpContext Http => accessor.HttpContext!;
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private string? CookieHash(string key) => Http.Request.Cookies[key] is string value ? Hash(value) : null;
    private CookieOptions Options(string path, DateTimeOffset? expiry = null) => new()
    {
        Path = path, HttpOnly = true, SameSite = SameSiteMode.Lax,
        Secure = !env.IsDevelopment() || Http.Request.IsHttps, Expires = expiry
    };

    public Task<Profile?> Start(Guid userId) => Issue(userId, null, DateTimeOffset.UtcNow);

    public async Task<Profile?> Refresh()
    {
        var previous = CookieHash(RefreshName);
        if (previous == null || await store.Find(previous) is not { } session) return null;
        return await Issue(session.UserId, previous, session.AuthenticatedAt);
    }

    private async Task<Profile?> Issue(Guid userId, string? previous, DateTimeOffset authenticatedAt)
    {
        var profile = await accounts.Read(userId);
        if (profile == null) return null;
        var access = jwt.CreateAccessToken(userId, profile.RoleCode, profile.Email, authenticatedAt);
        var refresh = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        if (!await store.Save(userId, Hash(access.Token), Hash(refresh), previous)) return null;
        Http.Response.Cookies.Append(Access, access.Token, Options("/", access.ExpiresAt));
        Http.Response.Cookies.Append(RefreshName, refresh, Options("/api/auth", DateTimeOffset.UtcNow.AddDays(7)));
        return profile;
    }

    public async Task Logout(Guid? allForUser = null)
    {
        await store.Revoke(CookieHash(RefreshName), CookieHash(Access), allForUser);
        Http.Response.Cookies.Delete(Access, Options("/"));
        Http.Response.Cookies.Delete(RefreshName, Options("/api/auth"));
    }
}
