using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Application.Features.Authentication.Google.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookNPlay.Infrastructure.Features.Authentication.Google;

public sealed class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly GoogleSettings _settings;
    private readonly ILogger<GoogleTokenValidator> _logger;

    public GoogleTokenValidator(
        IOptions<GoogleSettings> options,
        ILogger<GoogleTokenValidator> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public Task<GoogleUserInfo?> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        _ = _settings;
        _ = _logger;

        return Task.FromException<GoogleUserInfo?>(
            new NotImplementedException("Google ID token validation is not implemented yet."));
    }
}
