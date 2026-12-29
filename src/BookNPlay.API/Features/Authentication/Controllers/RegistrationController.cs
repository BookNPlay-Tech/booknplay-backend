using BookNPlay.API.Features.Authentication.Models;
using BookNPlay.Application.Features.Authentication.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BookNPlay.API.Features.Authentication.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class RegistrationController(
    IAccounts accounts,
    ILoginChallenges challenges,
    IPasswordHasher<string> passwords) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-start")]
    [ProducesResponseType(typeof(AuthChallengeResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Register(RegistrationRequest input)
    {
        var username = input.Username.Trim();
        if (await accounts.Taken(username, input.PhoneNumber))
            return Conflict(new { message = "Username or phone already registered." });

        var registration = new Registration(
            username,
            passwords.HashPassword(username, input.Password),
            input.FullName.Trim(),
            input.City.Trim(),
            input.PhoneNumber);

        var challengeId = await challenges.Start(input.PhoneNumber, null, registration);
        return Ok(new AuthChallengeResponse(challengeId));
    }
}
