using System.Net;
using System.Net.Mail;
using Tokseed.Api.Exceptions;

namespace Tokseed.Api.Services;

public sealed class PasswordResetMail(IConfiguration config, ILogger<PasswordResetMail> logger)
{
    public void RequireConfiguration()
    {
        if (string.IsNullOrWhiteSpace(config["Smtp:Host"]) || !MailAddress.TryCreate(config["Smtp:From"], out _) ||
            !Uri.TryCreate(config["Smtp:PublicUrl"], UriKind.Absolute, out var url) || url.Scheme != "https")
            throw new ApiException(503, "Восстановление пароля временно недоступно.");
    }

    public async Task Send(string email, string resetToken, CancellationToken token)
    {
        var page = new Uri(new Uri(config["Smtp:PublicUrl"]!), "/reset-password");
        var link = page.AbsoluteUri + "#email=" + Uri.EscapeDataString(email) + "&token=" + Uri.EscapeDataString(resetToken);
        using var message = new MailMessage(config["Smtp:From"]!, email, "Сброс пароля",
            $"Чтобы задать новый пароль, откройте ссылку:\n{link}");
        using var smtp = new SmtpClient(config["Smtp:Host"]!, config.GetValue("Smtp:Port", 587)) { EnableSsl = true };
        if (config["Smtp:Username"] is { Length: > 0 } user)
            smtp.Credentials = new NetworkCredential(user, config["Smtp:Password"]);
        try { await smtp.SendMailAsync(message, token); }
        catch (SmtpException) { logger.LogWarning("Password reset email delivery failed."); }
    }
}
