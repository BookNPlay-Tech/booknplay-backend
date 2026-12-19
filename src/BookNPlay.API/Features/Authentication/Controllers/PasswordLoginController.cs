using BookNPlay.API.Features.Authentication.Models;
using BookNPlay.Application.Features.Authentication.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BookNPlay.API.Features.Authentication.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class PasswordLoginController(
    IAccounts accounts,
    ILoginChallenges challenges,
    IPasswordHasher<string> passwords) : ControllerBase
{
    [HttpPost("password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-start")]
    [ProducesResponseType(typeof(AuthChallengeResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> StartLogin(CredentialsRequest input)
    {
        var username = input.Username.Trim();
        var account = await accounts.Find(username);
        if (account is null)
        {
            passwords.HashPassword(username, input.Password);
            return InvalidCredentials();
        }

        if (passwords.VerifyHashedPassword(username, account.PasswordHash, input.Password)
            == PasswordVerificationResult.Failed)
            return InvalidCredentials();

        var challengeId = await challenges.Start(account.PhoneNumber, account.UserId, null);
        return Ok(new AuthChallengeResponse(challengeId));
    }

    private IActionResult InvalidCredentials() =>
        Unauthorized(new { message = "Invalid username or password." });
}
