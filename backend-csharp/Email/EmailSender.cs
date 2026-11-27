using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace backend_csharp.Email;

// Configuração do e-mail de envio (seção "Email" do appsettings / user-secrets)
public class EmailOptions
{
    public string Host { get; set; } = "";        // ex.: smtp.gmail.com
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";        // conta que envia
    public string Password { get; set; } = "";    // senha de app (NUNCA no appsettings.json!)
    public string From { get; set; } = "";        // endereço que aparece como remetente
    public string FromName { get; set; } = "TaskFlow";

    public bool IsConfigured => Host != "" && User != "" && Password != "";
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string html, string text);
}

// Envia e-mails de verdade por SMTP (Gmail, Outlook, Brevo, etc.)
public class SmtpEmailSender(EmailOptions options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string html, string text)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(options.FromName, options.From == "" ? options.User : options.From));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = html, TextBody = text }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(options.Host, options.Port, SecureSocketOptions.StartTlsWhenAvailable);
        await client.AuthenticateAsync(options.User, options.Password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
        logger.LogInformation("E-mail \"{Subject}\" enviado.", subject);
    }
}

// Modo de teste (só em Development, quando o SMTP não está configurado):
// em vez de enviar, mostra o e-mail no terminal do backend.
public class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string html, string text)
    {
        logger.LogWarning(
            "\n===== E-MAIL (modo teste, não foi enviado de verdade) =====\nPara: {To}\nAssunto: {Subject}\n\n{Text}\n===========================================================",
            to, subject, text);
        return Task.CompletedTask;
    }
}

// Modelos dos e-mails que o TaskFlow envia
public static class EmailTemplates
{
    public static (string Subject, string Html, string Text) ConfirmationCode(string name, string code) => Build(
        "Seu código de confirmação do TaskFlow",
        name,
        "Use o código abaixo para confirmar seu e-mail e ativar sua conta:",
        code);

    public static (string Subject, string Html, string Text) PasswordResetCode(string name, string code) => Build(
        "Código para trocar sua senha do TaskFlow",
        name,
        "Recebemos um pedido para trocar sua senha. Use o código abaixo:",
        code);

    private static (string, string, string) Build(string subject, string name, string intro, string code)
    {
        var safeName = System.Net.WebUtility.HtmlEncode(name);
        var html = $"""
            <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;color:#17202d">
              <h2 style="color:#2764e7">TaskFlow</h2>
              <p>Olá, {safeName}!</p>
              <p>{intro}</p>
              <p style="font-size:32px;font-weight:bold;letter-spacing:8px;background:#f5f8ff;padding:16px;text-align:center;border-radius:8px">{code}</p>
              <p style="color:#7d8796;font-size:13px">O código vale por alguns minutos. Se não foi você, pode ignorar este e-mail.</p>
            </div>
            """;
        var text = $"Olá, {name}!\n\n{intro}\n\n    {code}\n\nO código vale por alguns minutos. Se não foi você, pode ignorar este e-mail.";
        return (subject, html, text);
    }
}
