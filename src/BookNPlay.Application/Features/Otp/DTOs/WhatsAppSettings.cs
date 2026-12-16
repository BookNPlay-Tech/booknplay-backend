namespace BookNPlay.Application.Features.Otp.DTOs
{
    public sealed class WhatsAppSettings
    {
        public string BaseUrl { get; set; } = "https://graph.facebook.com";
        public string ApiVersion { get; set; } = string.Empty;
        public string PhoneNumberId { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public string LanguageCode { get; set; } = "en";
    }
}
