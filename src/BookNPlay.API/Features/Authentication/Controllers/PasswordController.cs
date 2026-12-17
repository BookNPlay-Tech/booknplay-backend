using System.ComponentModel.DataAnnotations;
using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BookNPlay.API.Features.Authentication.Controllers;

[ApiController, Route("api/auth"), EnableRateLimiting("otp")]
public sealed class PasswordController(IAccounts accounts, ILoginChallenges challenges,
    IPasswordHasher<string> passwords, IOtpService codes, IOptions<OtpSettings> settings,
    IBrowserSession session) : ControllerBase
{
    private const string Phone = @"^\+91[6-9][0-9]{9}$";
    private const string Handle = @"^[a-zA-Z0-9_.-]{3,40}$";
    public record Signup([Required, RegularExpression(Handle)] string Username,
        [Required, StringLength(128, MinimumLength = 12)] string Password,
        [Required, RegularExpression(Phone)] string PhoneNumber,
        [Required, StringLength(100)] string FullName, [Required, StringLength(100)] string City);
    public record Credentials([Required, RegularExpression(Handle)] string Username,
        [Required, StringLength(128)] string Password);
    public record ChallengeInput([Required, RegularExpression("^[A-F0-9]{64}$")] string ChallengeId,
        [Required, RegularExpression(Phone)] string PhoneNumber, string? Otp = null);

    [HttpPost("register")]
    public async Task<IActionResult> Register(Signup input)
    {
        if (await accounts.Taken(input.Username, input.PhoneNumber)) return Duplicate();
        var registration = new Registration(input.Username, passwords.HashPassword(input.Username, input.Password),
            input.FullName.Trim(), input.City.Trim(), input.PhoneNumber);
        return Ok(new { challengeId = await challenges.Start(input.PhoneNumber, null, registration) });
    }

    [HttpPost("password")]
    public async Task<IActionResult> Password(Credentials input)
    {
        var account = await accounts.Find(input.Username);
        if (account == null)
        {
            passwords.HashPassword(input.Username, input.Password);
            return InvalidCredentials();
        }
        if (passwords.VerifyHashedPassword(input.Username, account.PasswordHash, input.Password)
            == PasswordVerificationResult.Failed) return InvalidCredentials();
        return Ok(new { challengeId = await challenges.Start(account.PhoneNumber, account.UserId, null) });
    }

    [HttpPost("otp/send"), HttpPost("otp/resend")]
    public async Task<IActionResult> Send(ChallengeInput input, CancellationToken ct)
    {
        var pending = await challenges.Read(input.ChallengeId);
        if (pending == null || pending.PhoneNumber != input.PhoneNumber) return InvalidChallenge();
        var cooldown = settings.Value.ResendCooldownInSeconds;
        if (!await challenges.AllowSend(pending.PhoneNumber, cooldown))
            return StatusCode(429, new { message = "Wait before requesting a new code.", retryAfterSeconds = cooldown });
        try
        {
            var result = await codes.SendOtpAsync(new(pending.PhoneNumber, OtpPurpose.PhoneVerification, pending.Reference), ct);
            return result.Success ? Ok(result with { RetryAfterSeconds = cooldown }) : BadRequest(result);
        }
        catch (OtpDeliveryException) { return StatusCode(502, new { message = "Could not deliver the code. Try again later." }); }
    }

    [HttpPost("otp/verify")]
    public async Task<IActionResult> Verify(ChallengeInput input, CancellationToken ct)
    {
        var pending = await challenges.Read(input.ChallengeId);
        if (pending == null || pending.PhoneNumber != input.PhoneNumber || input.Otp?.Length != settings.Value.Length)
            return InvalidChallenge();
        if (!await challenges.AllowAttempt(input.ChallengeId, settings.Value.MaxVerificationAttempts))
            return StatusCode(429, new { message = "Too many attempts. Start again." });
        var verified = await codes.VerifyOtpAsync(new(pending.PhoneNumber, input.Otp, OtpPurpose.PhoneVerification, pending.Reference), ct);
        if (!verified.Success) return BadRequest(verified);
        if (!await challenges.Consume(input.ChallengeId)) return InvalidChallenge();
        var userId = pending.Registration == null ? pending.UserId : await accounts.Register(pending.Registration);
        if (!userId.HasValue) return Duplicate();
        var profile = await session.Start(userId.Value);
        return profile == null ? Unauthorized() : Ok(profile);
    }

    private IActionResult InvalidChallenge() => BadRequest(new { message = "Check your phone number or start again." });
    private IActionResult InvalidCredentials() => Unauthorized(new { message = "Invalid username or password." });
    private IActionResult Duplicate() => Conflict(new { message = "Username or phone already registered." });
}
