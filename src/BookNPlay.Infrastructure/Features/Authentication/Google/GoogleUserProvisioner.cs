using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Infrastructure.Database;
using Microsoft.Extensions.Logging;

namespace BookNPlay.Infrastructure.Features.Authentication.Google;

public sealed class GoogleUserProvisioner : IGoogleUserProvisioner
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<GoogleUserProvisioner> _logger;

    public GoogleUserProvisioner(
        IDbConnectionFactory connectionFactory,
        ILogger<GoogleUserProvisioner> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public Task<GoogleLoginResult> FindOrCreateUserAsync(
        GoogleUserInfo googleUser,
        CancellationToken cancellationToken = default)
    {
        _ = _connectionFactory;
        _ = _logger;

        return Task.FromException<GoogleLoginResult>(
            new NotImplementedException("Google user provisioning is not implemented yet."));
    }
}
