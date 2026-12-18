using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Application.Features.Authentication.Login;
using System.ComponentModel.DataAnnotations;
using BookNPlay.Domain.Enums.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Features.Authentication.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IGoogleTokenValidator _googleTokenValidator;
    private readonly IGoogleUserProvisioner _googleUserProvisioner;
    private readonly IGoogleAccountLinker _googleAccountLinker;
    private readonly IBrowserSession _session;

    public AuthController(
        IGoogleTokenValidator googleTokenValidator,
        IGoogleUserProvisioner googleUserProvisioner,
        IGoogleAccountLinker googleAccountLinker,
        IBrowserSession session)
    {
        _googleTokenValidator = googleTokenValidator;
        _googleUserProvisioner = googleUserProvisioner;
        _googleAccountLinker = googleAccountLinker;
        _session = session;
    }

    [HttpPost("google")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Profile), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Profile>> GoogleLogin(
        [FromBody] GoogleLoginRequest request,
        CancellationToken cancellationToken)
    {
        var googleUser = await _googleTokenValidator.ValidateIdTokenAsync(
            request.IdToken,
            cancellationToken);

        if (googleUser is null)
        {
            return Unauthorized(new { message = "Invalid Google token." });
        }

        var login = await _googleUserProvisioner.FindOrCreateUserAsync(
            googleUser,
            cancellationToken);

        if (login.AccountStatus != AccountStatus.Active)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Account is not active." });
        }

        if (login.LinkRequired)
        {
            return Conflict(new
            {
                code = "google_link_required",
                challengeId = login.LinkChallengeId,
                message = "This Google email belongs to an existing account. Sign in with your username and phone OTP to link Google."
            });
        }

        var profile = await _session.Start(login.UserId);
        return profile == null ? Unauthorized() : Ok(profile);
    }

    [Authorize, HttpPost("link/google")]
    [ProducesResponseType(typeof(Profile), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LinkGoogle(
        [FromBody] GoogleLinkRequest request,
        [FromServices] IAccounts accounts,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!HasRecentAuthentication())
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new
                {
                    code = "reauth_required",
                    message = "Sign in again before linking Google."
                });
        }

        var googleUser = await _googleTokenValidator.ValidateIdTokenAsync(
            request.IdToken,
            cancellationToken);

        if (googleUser is null)
        {
            return Unauthorized(new { message = "Invalid Google token." });
        }

        var result = await _googleAccountLinker.LinkAsync(
            userId,
            request.ChallengeId,
            googleUser,
            cancellationToken);

        return result.Status switch
        {
            GoogleLinkStatus.Linked => await accounts.Read(userId) is { } profile
                ? Ok(profile)
                : Unauthorized(),
            GoogleLinkStatus.InvalidChallenge => BadRequest(new
            {
                message = "This linking request is invalid or has expired."
            }),
            GoogleLinkStatus.UserMismatch => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Sign in with the account that started the linking request." }),
            GoogleLinkStatus.IdentityAlreadyLinked => Conflict(new
            {
                message = "This Google account is already linked to another account."
            }),
            GoogleLinkStatus.AccountInactive => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Account is not active." }),
            GoogleLinkStatus.UnverifiedEmail => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Google email must be verified." }),
            _ => BadRequest(new { message = "Could not link Google account." })
        };
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh() => await _session.Refresh() is { } user ? Ok(user) : Unauthorized();

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _session.Logout();
        return NoContent();
    }

    [Authorize, HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll()
    {
        await _session.Logout(Guid.Parse(User.FindFirst("sub")!.Value));
        return NoContent();
    }

    public record ProfileInput([Required, StringLength(100)] string FullName, [Required, StringLength(100)] string City);

    [Authorize, HttpPut("profile")]
    public async Task<IActionResult> Update(ProfileInput input, [FromServices] IAccounts accounts)
    {
        var id = Guid.Parse(User.FindFirst("sub")!.Value);
        await accounts.Update(id, input.FullName.Trim(), input.City.Trim());
        return Ok(await accounts.Read(id));
    }

    private bool TryGetUserId(out Guid userId)
    {
        return Guid.TryParse(User.FindFirst("sub")?.Value, out userId);
    }

    private bool HasRecentAuthentication()
    {
        const int recentMinutes = 10;
        var value = User.FindFirst("auth_time")?.Value;
        if (!long.TryParse(value, out var unixSeconds))
        {
            return false;
        }

        var age = DateTimeOffset.UtcNow
            - DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        return age >= TimeSpan.FromSeconds(-30)
            && age <= TimeSpan.FromMinutes(recentMinutes);
    }
}
