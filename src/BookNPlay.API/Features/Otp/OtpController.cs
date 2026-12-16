using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BookNPlay.API.Features.Otp
{
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("otp")]
    public sealed class OtpController : ControllerBase
    {
        private readonly IOtpService _otpService;
        public OtpController(IOtpService otpService)
        {
            _otpService = otpService;
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendOtp([FromBody] SendOtpRequest request, CancellationToken cancellationToken)
        {
            var result = await _otpService.SendOtpAsync(request,cancellationToken);

            return result.Success? Ok(result) : BadRequest(result);
        }

        [HttpPost("verify")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken cancellationToken)
        {
            var result = await _otpService.VerifyOtpAsync(request, cancellationToken);

            return result.Success? Ok(result): BadRequest(result);
        }
    }
}
