using Mizan.Services;

namespace Mizan.Tests;

/// <summary>Gerçek e-posta göndermez; denemeleri sayar.</summary>
internal sealed class SahteEposta : IEmailService
{
    public bool Calisiyor;
    public bool AyarliMi { get; init; } = true;
    public int Deneme;
    public string SonIcerik = "";

    public Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        Deneme++;
        SonIcerik = htmlBody;
        return Task.FromResult(Calisiyor);
    }
}
