using backend_csharp.Email;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace backend_csharp.Tests.Infra;

// Sobe o TaskFlow inteiro em memória para os testes:
// - banco SQLite num arquivo temporário (apagado no fim)
// - e-mails capturados pelo FakeEmailSender em vez de enviados
// - limite de tentativas alto (os testes fazem muitos logins seguidos)
public class TestApp : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"taskflow-test-{Guid.NewGuid():N}.db");

    public FakeEmailSender Emails { get; } = new();

    // Tentativas por minuto nas rotas de login/código (o padrão do app é 10)
    public int PermitLimit { get; init; } = 10_000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseSetting("RateLimit:PermitLimit", PermitLimit.ToString());

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            // Chaves de criptografia só na memória (não escreve na pasta keys do projeto)
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools(); // libera o arquivo para poder apagar
        try { File.Delete(_dbPath); } catch (IOException) { /* arquivo temporário: tudo bem se sobrar */ }
    }
}
