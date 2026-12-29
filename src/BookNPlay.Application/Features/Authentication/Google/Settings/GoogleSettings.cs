namespace BookNPlay.Application.Features.Authentication.Google.Settings;

public sealed class GoogleSettings
{
    public const string SectionName = "Google";

    public string[] ClientIds { get; set; } = [];
}
