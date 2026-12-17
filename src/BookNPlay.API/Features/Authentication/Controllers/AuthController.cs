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
    private readonly IBrowserSession _session;

    public AuthController(
        IGoogleTokenValidator googleTokenValidator,
        IGoogleUserProvisioner googleUserProvisioner,
        IBrowserSession session)
    {
        _googleTokenValidator = googleTokenValidator;
        _googleUserProvisioner = googleUserProvisioner;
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

        var profile = await _session.Start(login.UserId);
        return profile == null ? Unauthorized() : Ok(profile);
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
}
