using BookNPlay.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;


namespace BookNplay.Infrastructure.Email
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(_settings.Host) ||
                string.IsNullOrWhiteSpace(_settings.SenderEmail) ||
                string.IsNullOrWhiteSpace(_settings.Password))
            {
                throw new InvalidOperationException("Email settings are not configured. Set Email__Host, Email__Port, Email__SenderEmail, and Email__Password.");
            }

            var senderName = string.IsNullOrWhiteSpace(_settings.SenderName) ? "BookNPlay" : _settings.SenderName.Trim();
            var senderEmail = _settings.SenderEmail.Trim();

            using var message = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(to.Trim());

            using var smtp = new SmtpClient(_settings.Host.Trim(), _settings.Port)
            {
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(senderEmail, _settings.Password)
            };

            await smtp.SendMailAsync(message);
        }
    }
}
