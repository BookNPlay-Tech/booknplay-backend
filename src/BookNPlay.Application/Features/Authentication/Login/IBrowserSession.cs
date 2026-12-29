namespace BookNPlay.Application.Features.Authentication.Login;

public interface IBrowserSession
{
    Task<Profile?> Start(Guid userId);
    Task<Profile?> Refresh();
    Task Logout(Guid? allForUser = null);
}
