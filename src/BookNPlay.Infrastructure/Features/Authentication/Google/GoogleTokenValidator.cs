using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Application.Features.Authentication.Google.Settings;
using Google.Apis.Auth;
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

    public async Task<GoogleUserInfo?> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            return null;
        }

        var clientIds = _settings.ClientIds
            .Where(clientId => !string.IsNullOrWhiteSpace(clientId))
            .Select(clientId => clientId.Trim())
            .ToArray();

        if (clientIds.Length == 0)
        {
            throw new InvalidOperationException(
                "Google authentication is not configured. Configure 'Google:ClientIds'.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = clientIds
                });

            if (string.IsNullOrWhiteSpace(payload.Subject))
            {
                return null;
            }

            return new GoogleUserInfo(
                payload.Subject,
                payload.Email,
                Convert.ToBoolean(payload.EmailVerified),
                payload.Name,
                payload.Picture);
        }
        catch (InvalidJwtException exception)
        {
            _logger.LogWarning(exception, "Google ID token validation failed.");
            return null;
        }
    }
}
