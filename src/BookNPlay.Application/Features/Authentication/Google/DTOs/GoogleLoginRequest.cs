namespace BookNPlay.Application.Features.Authentication.Google.DTOs;

public sealed class GoogleLoginRequest
{
    public string IdToken { get; set; } = string.Empty;
}
