using BookNPlay.Application.Features.Authentication.Google.Settings;
using BookNPlay.Infrastructure.Features.Authentication.Google;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace BookNPlay.UnitTests.Features.Authentication.Google;

public sealed class GoogleTokenValidatorTests
{
    [Fact]
    public async Task ValidateIdTokenAsync_EmptyToken_ReturnsNull()
    {
        var validator = CreateValidator(["client-id"]);

        var result = await validator.ValidateIdTokenAsync(" ");

        Assert.Null(result);
    }

    [Fact]
    public async Task ValidateIdTokenAsync_MissingClientIds_Throws()
    {
        var validator = CreateValidator([]);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            validator.ValidateIdTokenAsync("some-token"));
    }

    [Fact]
    public async Task ValidateIdTokenAsync_Cancelled_ThrowsOperationCanceled()
    {
        var validator = CreateValidator(["client-id"]);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            validator.ValidateIdTokenAsync("some-token", cancellation.Token));
    }

    [Fact]
    public async Task ValidateIdTokenAsync_InvalidToken_ReturnsNull()
    {
        var validator = CreateValidator(["client-id"]);

        var result = await validator.ValidateIdTokenAsync("not-a-valid-google-id-token");

        Assert.Null(result);
    }

    private static GoogleTokenValidator CreateValidator(string[] clientIds)
    {
        var settings = new GoogleSettings
        {
            ClientIds = clientIds
        };

        return new GoogleTokenValidator(
            Options.Create(settings),
            NullLogger<GoogleTokenValidator>.Instance);
    }
}
