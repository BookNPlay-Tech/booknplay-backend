namespace BookNPlay.Application.Features.Authentication.Sessions;

public interface ISessionStore
{
    Task<bool> Save(Guid userId, string access, string refresh, string? previous);
    Task<Guid?> Owner(string refresh);
    Task<bool> Active(string access, Guid userId, string role);
    Task Revoke(string? refresh, string? access, Guid? allForUser);
}
