using BookNPlay.API.Features.Authentication.Models;
using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BookNPlay.API.Features.Authentication.Controllers;

[ApiController]
[Route("api/auth/otp")]
[EnableRateLimiting("otp")]
public sealed class AuthOtpController(
    ILoginChallenges challenges,
    IOtpService codes,
    IOptions<OtpSettings> settings,
    IAccounts accounts,
    IBrowserSession session) : ControllerBase
{
    [HttpPost("send")]
    [HttpPost("resend")]
    [AllowAnonymous]
    public async Task<IActionResult> Send(SendAuthOtpRequest input, CancellationToken ct)
    {
        var pending = await challenges.Read(input.ChallengeId);
        if (pending is null || pending.PhoneNumber != input.PhoneNumber)
            return InvalidChallenge();

        var cooldown = settings.Value.ResendCooldownInSeconds;
        var reservation = await challenges.ReserveSend(pending.PhoneNumber, cooldown);
        if (reservation is null)
            return StatusCode(429, new { message = "Wait before requesting a new code.", retryAfterSeconds = cooldown });

        try
        {
            var result = await codes.SendOtpAsync(
                new(pending.PhoneNumber, OtpPurpose.PhoneVerification, pending.Reference), ct);
            if (result.Success) return Ok(result with { RetryAfterSeconds = cooldown });

            await challenges.ReleaseSend(pending.PhoneNumber, reservation);
            return BadRequest(result);
        }
        catch (Exception exception)
        {
            await challenges.ReleaseSend(pending.PhoneNumber, reservation);
            if (exception is OtpDeliveryException)
                return StatusCode(502, new { message = "Could not deliver the code. Try again later." });
            throw;
        }
    }

    [HttpPost("verify")]
    [AllowAnonymous]
    public async Task<IActionResult> Verify(VerifyAuthOtpRequest input, CancellationToken ct)
    {
        var pending = await challenges.Read(input.ChallengeId);
        if (pending is null || pending.PhoneNumber != input.PhoneNumber || input.Otp?.Length != settings.Value.Length)
            return InvalidChallenge();

        if (!await challenges.AllowAttempt(input.ChallengeId, settings.Value.MaxVerificationAttempts))
            return StatusCode(429, new { message = "Too many attempts. Start again." });

        var verified = await codes.VerifyOtpAsync(
            new(pending.PhoneNumber, input.Otp, OtpPurpose.PhoneVerification, pending.Reference), ct);
        if (!verified.Success) return BadRequest(verified);
        if (!await challenges.Consume(input.ChallengeId)) return InvalidChallenge();

        var userId = pending.Registration is null
            ? pending.UserId
            : await accounts.Register(pending.Registration);
        if (!userId.HasValue)
            return Conflict(new { message = "Username or phone already registered." });

        var profile = await session.Start(userId.Value);
        return profile is null ? Unauthorized() : Ok(profile);
    }

    private IActionResult InvalidChallenge() =>
        BadRequest(new { message = "Check your phone number or start again." });
}
