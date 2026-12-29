using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Features.Users.Profile.Queries.GetMyProfile;
using BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;
using BookNPlay.Application.Features.Users.Profile.Commands.SendPhoneChangeOtp;
using BookNPlay.Application.Features.Users.Profile.Commands.VerifyPhoneChangeOtp;
using BookNPlay.Application.Features.Users.Profile.Commands.UploadProfileImage;
using BookNPlay.Application.Features.Users.Profile.Commands.DeleteProfileImage;
using BookNPlay.API.Features.User.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Features.User;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly ISender _sender;

    public UsersController(ISender sender)
    {
        _sender = sender;
    }

    // Get my profile
    [HttpGet("profile")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDto>> GetMyProfile(
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetMyProfileQuery(), cancellationToken);

        return Ok(result);
    }

    // Update profile
    [HttpPut("profile")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMyProfile(
    [FromBody] UpdateUserProfileCommand command, CancellationToken cancellationToken)
{
    var result = await _sender.Send(command, cancellationToken);
    return Ok(result);
}

    // Send phone change OTP
    [HttpPost("profile/phone/change")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SendPhoneChangeOtp(
        [FromBody] ChangePhoneNumberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new SendPhoneChangeOtpCommand(request.PhoneNumber),
            cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }

    // Verify phone change OTP
    [HttpPost("profile/phone/change/verify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VerifyPhoneChangeOtp(
        [FromBody] VerifyPhoneChangeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new VerifyPhoneChangeOtpCommand(
                request.PhoneNumber,
                request.Otp),
            cancellationToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }
    
    
// Upload or replace profile image
    [HttpPost("profile/image")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadProfileImage(
        [FromForm] UploadProfileImageRequest request,
        CancellationToken cancellationToken)
    {
        await using var stream = request.File.OpenReadStream();
        var command = new UploadProfileImageCommand(
            stream,
            request.File.FileName,
            request.File.ContentType,
            request.File.Length);

        var result = await _sender.Send(command, cancellationToken);

        return Ok(result);
    }


[HttpDelete("profile/image")]
public async Task<IActionResult> DeleteProfileImage(CancellationToken cancellationToken)
{
    var result = await _sender.Send(new DeleteProfileImageCommand(), cancellationToken);
    return Ok(result);
}

}