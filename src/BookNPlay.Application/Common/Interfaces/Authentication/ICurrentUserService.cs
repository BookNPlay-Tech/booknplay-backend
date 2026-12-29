namespace BookNPlay.Application.Common.Interfaces.Authentication;

public interface ICurrentUserService
{
    Guid UserId { get; }
}