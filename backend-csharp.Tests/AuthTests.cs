using System.Net;
using backend_csharp.Tests.Infra;

namespace backend_csharp.Tests;

// Cadastro, confirmação de e-mail e login
public class AuthTests(TestApp app) : IClassFixture<TestApp>
{
    [Fact]
    public async Task Cadastro_envia_codigo_e_nao_deixa_logado()
    {
        var client = app.NewClient();
        var email = Api.NewEmail();

        var register = await client.Post("/api/auth/register", new { name = "Ana", email, password = Api.StrongPassword });

        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        Assert.Single(app.Emails.SentTo(email));
        Assert.Matches(@"^\d{6}$", app.Emails.LastCodeFor(email));
        // Ainda não confirmou: não está logado
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_sem_confirmar_email_e_recusado_e_manda_novo_codigo()
    {
        var client = app.NewClient();
        var email = Api.NewEmail();
        await client.Post("/api/auth/register", new { name = "Ana", email, password = Api.StrongPassword });

        var login = await client.Post("/api/auth/login", new { email, password = Api.StrongPassword });

        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);
        Assert.Contains("emailNotConfirmed", (await login.Errors()).Keys);
        Assert.Equal(2, app.Emails.SentTo(email).Count);
    }

    [Fact]
    public async Task Codigo_errado_nao_confirma_e_codigo_certo_confirma_e_entra()
    {
        var client = app.NewClient();
        var email = Api.NewEmail();
        await client.Post("/api/auth/register", new { name = "Ana", email, password = Api.StrongPassword });

        var wrong = await client.Post("/api/auth/confirm-email", new { email, code = "000000" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var right = await client.Post("/api/auth/confirm-email", new { email, code = app.Emails.LastCodeFor(email) });
        Assert.Equal(HttpStatusCode.OK, right.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Confirmar_conta_ja_confirmada_com_codigo_qualquer_nao_faz_login()
    {
        // Falha grave se passar: qualquer um entraria na conta de outra pessoa só sabendo o e-mail
        var email = await app.NewClient().RegisterAndConfirm(app);
        var attacker = app.NewClient();

        var response = await attacker.Post("/api/auth/confirm-email", new { email, code = "123456" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await attacker.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Email_repetido_e_recusado()
    {
        var email = await app.NewClient().RegisterAndConfirm(app);

        var again = await app.NewClient().Post("/api/auth/register", new { name = "Outra", email, password = Api.StrongPassword });

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Contains("Já existe uma conta com este e-mail.", (await again.Errors())["register"]);
    }

    [Theory]
    [InlineData("curta1", "A senha precisa ter pelo menos 8 caracteres.")]
    [InlineData("semnumeroaqui", "A senha precisa ter pelo menos um número.")]
    public async Task Senha_fraca_e_recusada_com_mensagem_em_portugues(string password, string message)
    {
        var response = await app.NewClient().Post("/api/auth/register", new { name = "Ana", email = Api.NewEmail(), password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, (await response.Errors())["register"]);
    }

    [Fact]
    public async Task Senha_errada_e_email_inexistente_dao_a_mesma_mensagem()
    {
        var email = await app.NewClient().RegisterAndConfirm(app);

        var wrongPassword = await app.NewClient().Post("/api/auth/login", new { email, password = "errada12345" });
        var unknownEmail = await app.NewClient().Post("/api/auth/login", new { email = Api.NewEmail(), password = "errada12345" });

        Assert.Equal(HttpStatusCode.BadRequest, wrongPassword.StatusCode);
        Assert.Equal((await wrongPassword.Errors())["login"], (await unknownEmail.Errors())["login"]);
    }

    [Fact]
    public async Task Cinco_senhas_erradas_bloqueiam_a_conta()
    {
        var email = await app.NewClient().RegisterAndConfirm(app);
        var client = app.NewClient();

        for (var i = 0; i < 5; i++)
            await client.Post("/api/auth/login", new { email, password = "errada12345" });
        var withRightPassword = await client.Post("/api/auth/login", new { email, password = Api.StrongPassword });

        Assert.Equal(HttpStatusCode.BadRequest, withRightPassword.StatusCode);
        Assert.Contains("Muitas tentativas", (await withRightPassword.Errors())["login"][0]);
    }

    [Fact]
    public async Task Logout_encerra_a_sessao()
    {
        var client = app.NewClient();
        await client.RegisterAndConfirm(app);

        await client.Post("/api/auth/logout");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
}
