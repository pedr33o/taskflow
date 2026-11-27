using System.Net;
using backend_csharp.Tests.Infra;

namespace backend_csharp.Tests;

// Proteções gerais: cabeçalhos de segurança e rotas inexistentes
public class SecurityTests(TestApp app) : IClassFixture<TestApp>
{
    [Fact]
    public async Task Respostas_tem_cabecalhos_de_seguranca()
    {
        var response = await app.NewClient().GetAsync("/api");

        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Rota_de_api_inexistente_da_404()
    {
        var response = await app.NewClient().GetAsync("/api/nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cookie_de_login_e_HttpOnly()
    {
        var client = app.NewClient();
        var email = Api.NewEmail();
        await client.Post("/api/auth/register", new { name = "Ana", email, password = Api.StrongPassword });

        var confirm = await client.Post("/api/auth/confirm-email", new { email, code = app.Emails.LastCodeFor(email) });

        var cookie = confirm.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("taskflow.auth="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }
}

// Limite de tentativas: usa um app próprio com limite baixo (3 por minuto)
public class RateLimitTests : IDisposable
{
    private readonly TestApp _app = new() { PermitLimit = 3 };

    [Fact]
    public async Task Muitas_tentativas_de_login_sao_bloqueadas()
    {
        var client = _app.NewClient();
        var body = new { email = Api.NewEmail(), password = "qualquer123" };

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await client.Post("/api/auth/login", body)).StatusCode);

        var blocked = await client.Post("/api/auth/login", body);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Contains("Muitas tentativas", (await blocked.Errors())["rateLimit"][0]);
    }

    public void Dispose() => _app.Dispose();
}
