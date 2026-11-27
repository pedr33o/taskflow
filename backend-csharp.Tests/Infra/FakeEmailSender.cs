using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using backend_csharp.Email;

namespace backend_csharp.Tests.Infra;

// "Carteiro falso": em vez de enviar, guarda os e-mails para o teste conferir
public partial class FakeEmailSender : IEmailSender
{
    public record SentEmail(string To, string Subject, string Text);

    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public Task SendAsync(string to, string subject, string html, string text)
    {
        _sent.Enqueue(new SentEmail(to, subject, text));
        return Task.CompletedTask;
    }

    public IReadOnlyList<SentEmail> SentTo(string email) =>
        _sent.Where(e => e.To.Equals(email, StringComparison.OrdinalIgnoreCase)).ToList();

    // Pega o código de 6 dígitos do último e-mail enviado para esse endereço
    public string LastCodeFor(string email)
    {
        var last = SentTo(email).LastOrDefault()
            ?? throw new InvalidOperationException($"Nenhum e-mail foi enviado para {email}.");
        return SixDigits().Match(last.Text).Value;
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex SixDigits();
}
