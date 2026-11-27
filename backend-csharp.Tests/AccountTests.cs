using System.Net;
using System.Net.Http.Json;
using backend_csharp.Tests.Infra;

namespace backend_csharp.Tests;

// Recuperação de senha, troca de senha, exportação de dados e exclusão de conta
public class AccountTests(TestApp app) : IClassFixture<TestApp>
{
    [Fact]
    public async Task Esqueci_a_senha_troca_a_senha_com_o_codigo()
    {
        var email = await app.NewClient().RegisterAndConfirm(app);
        var client = app.NewClient();

        Assert.Equal(HttpStatusCode.NoContent, (await client.Post("/api/auth/forgot-password", new { email })).StatusCode);
        var code = app.Emails.LastCodeFor(email);

        var reset = await client.Post("/api/auth/reset-password", new { email, code, newPassword = "novaSenha456" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        // Senha antiga não funciona mais; a nova funciona
        var oldLogin = await app.NewClient().Post("/api/auth/login", new { email, password = Api.StrongPassword });
        var newLogin = await app.NewClient().Post("/api/auth/login", new { email, password = "novaSenha456" });
        Assert.Equal(HttpStatusCode.BadRequest, oldLogin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        // O mesmo código não pode ser usado de novo
        var reuse = await app.NewClient().Post("/api/auth/reset-password", new { email, code, newPassword = "outraSenha789" });
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
    }

    [Fact]
    public async Task Esqueci_a_senha_com_email_inexistente_responde_igual_e_nao_envia_nada()
    {
        var email = Api.NewEmail();

        var response = await app.NewClient().Post("/api/auth/forgot-password", new { email });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(app.Emails.SentTo(email));
    }

    [Fact]
    public async Task Trocar_senha_exige_a_senha_atual()
    {
        var client = app.NewClient();
        await client.RegisterAndConfirm(app);

        var wrong = await client.Post("/api/auth/me/password", new { currentPassword = "naoEhEssa1", newPassword = "novaSenha456" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Contains("A senha atual está incorreta.", (await wrong.Errors())["password"]);

        var right = await client.Post("/api/auth/me/password", new { currentPassword = Api.StrongPassword, newPassword = "novaSenha456" });
        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
    }

    [Fact]
    public async Task Exportar_dados_traz_conta_e_tarefas_sem_senha()
    {
        var client = app.NewClient();
        var email = await client.RegisterAndConfirm(app);
        await client.CreateTask("Minha tarefa");

        var response = await client.GetAsync("/api/auth/me/export");
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Contains(email, json);
        Assert.Contains("Minha tarefa", json);
        Assert.DoesNotContain("PasswordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SecurityStamp", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Excluir_conta_exige_senha_e_apaga_tudo()
    {
        var client = app.NewClient();
        var email = await client.RegisterAndConfirm(app);
        await client.CreateTask();

        var wrong = await client.Post("/api/auth/me/delete", new { password = "naoEhEssa1" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var right = await client.Post("/api/auth/me/delete", new { password = Api.StrongPassword });
        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);

        // Deslogou e a conta não existe mais
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        var login = await app.NewClient().Post("/api/auth/login", new { email, password = Api.StrongPassword });
        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);
    }

    [Fact]
    public async Task Mudar_nome_funciona_e_valida_tamanho()
    {
        var client = app.NewClient();
        await client.RegisterAndConfirm(app);

        var ok = await client.Put("/api/auth/me", new { name = "Novo Nome" });
        Assert.Equal("Novo Nome", (await ok.Content.ReadFromJsonAsync<UserResponse>())!.Name);

        var tooLong = await client.Put("/api/auth/me", new { name = new string('x', 41) });
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }
}
