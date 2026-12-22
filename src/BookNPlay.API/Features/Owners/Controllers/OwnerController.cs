using BookNPlay.Application.Features.Owners.DTOs;
using BookNPlay.Application.Features.Owners.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BookNPlay.API.Features.Owners.Controllers;

[ApiController]
[Route("api/owners")]
public class OwnerController : ControllerBase
{
    private readonly IOwnerService _ownerService;
    private readonly IOwnerInvitationService _invitationService;
    private readonly IConfiguration _configuration;

    public OwnerController(IOwnerService ownerService, IOwnerInvitationService invitationService, IConfiguration configuration)
    {
        _ownerService = ownerService;
        _invitationService = invitationService;
        _configuration = configuration;
    }

    [HttpPost("invitations")]
    [Authorize(Roles = "SUPER_ADMIN")]
    public async Task<IActionResult> CreateInvitation([FromBody] CreateOwnerInvitationRequest request)
    {
        var inviterId = GetUserId();
        var configuredBaseUrl = _configuration["App:OwnerInviteBaseUrl"];
        var baseUrl = string.IsNullOrWhiteSpace(configuredBaseUrl)
            ? $"{Request.Scheme}://{Request.Host}/owner/register"
            : configuredBaseUrl;

        try
        {
            var result = await _invitationService.CreateInvitationAsync(inviterId, request, baseUrl);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("register-by-invite")]
    [Authorize]
    public async Task<IActionResult> RegisterByInvite([FromBody] AcceptOwnerInvitationRequest request)
    {
        var userId = GetUserId();
        var email = User.FindFirst("email")?.Value ?? User.FindFirst(ClaimTypes.Email)?.Value;

        try
        {
            var ownerId = await _invitationService.AcceptInvitationAsync(userId, email, request);
            return CreatedAtAction(nameof(GetProfile), routeValues: null, value: new
            {
                Id = ownerId,
                Message = "Owner registration submitted successfully."
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("profile")]
    [Authorize(Roles = "TURF_OWNER")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetUserId();
        var owner = await _ownerService.GetOwnerProfileAsync(userId);
        return Ok(owner);
    }

    [HttpPut("profile")]
    [Authorize(Roles = "TURF_OWNER")]
    public async Task<IActionResult> UpdateProfile(UpdateOwnerProfileRequest request)
    {
        var userId = GetUserId();
        var updatedProfile = await _ownerService.UpdateProfileAsync(userId, request);
        if (!updatedProfile)
        {
            return NotFound(new { Message = "Owner profile not found." });
        }

        return Ok(new { Message = "Owner profile updated successfully." });
    }

    private Guid GetUserId()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                     ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(userId, out Guid id))
        {
            throw new UnauthorizedAccessException("Invalid or missing user ID.");
        }

        return id;
    }
}
