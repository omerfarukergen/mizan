using Mizan.Services;

namespace Mizan.Tests;

/// <summary>Gerçek e-posta göndermez; denemeleri sayar.</summary>
internal sealed class SahteEposta : IEmailService
{
    public bool Calisiyor;
    public int Deneme;

    public Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        Deneme++;
        return Task.FromResult(Calisiyor);
    }
}
