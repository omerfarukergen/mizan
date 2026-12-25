namespace Mizan.Services
{
    public interface IEmailService
    {
        /// <summary>Resend anahtarı ya da SMTP bilgileri girilmiş mi?</summary>
        bool AyarliMi { get; }

        Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
    }
}
