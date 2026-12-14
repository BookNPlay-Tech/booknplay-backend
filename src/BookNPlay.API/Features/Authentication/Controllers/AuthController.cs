using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Application.Features.Authentication.Jwt.Interfaces;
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
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(
        IGoogleTokenValidator googleTokenValidator,
        IGoogleUserProvisioner googleUserProvisioner,
        IJwtTokenService jwtTokenService)
    {
        _googleTokenValidator = googleTokenValidator;
        _googleUserProvisioner = googleUserProvisioner;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("google")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(GoogleLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GoogleLoginResponse>> GoogleLogin(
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

        var accessToken = _jwtTokenService.CreateAccessToken(
            login.UserId,
            login.RoleCode,
            login.Email);

        return Ok(new GoogleLoginResponse(
            accessToken.Token,
            accessToken.ExpiresAt,
            login.UserId,
            login.FullName,
            login.Email,
            login.RoleCode,
            login.IsNewUser));
    }
}
