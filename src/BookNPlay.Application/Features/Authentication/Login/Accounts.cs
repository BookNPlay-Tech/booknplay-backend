namespace BookNPlay.Application.Features.Authentication.Login;

public sealed record Registration(string Username, string PasswordHash, string FullName, string City, string PhoneNumber);
public sealed record LoginChallenge(string PhoneNumber, Guid? UserId, Registration? Registration, string Reference);
public sealed record PasswordAccount(Guid UserId, string PhoneNumber, string PasswordHash);
public sealed record Profile(Guid UserId, string FullName, string? Email, string RoleCode, string? City)
{
    public bool IsNewUser => string.IsNullOrWhiteSpace(City);
}

public interface IAccounts
{
    Task<bool> Taken(string username, string phone);
    Task<Guid?> Register(Registration registration);
    Task<PasswordAccount?> Find(string username);
    Task<Profile?> Read(Guid userId);
    Task Update(Guid userId, string fullName, string city);
}

public interface ILoginChallenges
{
    Task<string> Start(string phone, Guid? userId, Registration? registration);
    Task<LoginChallenge?> Read(string id);
    Task<bool> Consume(string id);
    Task<string?> ReserveSend(string phone, int cooldown);
    Task<bool> ReleaseSend(string phone, string reservation);
    Task<bool> AllowAttempt(string id, int limit);
}
