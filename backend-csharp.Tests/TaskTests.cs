using System.Net;
using System.Net.Http.Json;
using backend_csharp.Tests.Infra;

namespace backend_csharp.Tests;

// CRUD de tarefas e, principalmente, o isolamento entre usuários
public class TaskTests(TestApp app) : IClassFixture<TestApp>
{
    [Fact]
    public async Task Sem_login_nao_acessa_tarefas()
    {
        var client = app.NewClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tasks")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Post("/api/tasks", new { title = "x" })).StatusCode);
    }

    [Fact]
    public async Task Criar_listar_editar_e_excluir_tarefa()
    {
        var client = app.NewClient();
        await client.RegisterAndConfirm(app);

        // Criar
        var created = await client.Post("/api/tasks", new { title = "  Estudar C#  ", dueDate = "2026-12-01" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var task = (await created.Content.ReadFromJsonAsync<TaskResponse>())!;
        Assert.Equal("Estudar C#", task.Title);     // espaços removidos
        Assert.Equal("pending", task.Status);       // status padrão
        Assert.Equal("Geral", task.Tag);            // tag padrão
        Assert.Equal(new DateOnly(2026, 12, 1), task.DueDate);

        // Listar
        var list = await client.GetFromJsonAsync<List<TaskResponse>>("/api/tasks");
        Assert.Single(list!);

        // Editar
        var updated = await client.Put($"/api/tasks/{task.Id}", new { title = "Estudar C#", status = "completed", tag = "Estudos" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var edited = (await updated.Content.ReadFromJsonAsync<TaskResponse>())!;
        Assert.Equal("completed", edited.Status);
        Assert.Equal("Estudos", edited.Tag);

        // Excluir
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/tasks/{task.Id}")).StatusCode);
    }

    [Fact]
    public async Task Json_da_tarefa_nao_mostra_o_dono()
    {
        var client = app.NewClient();
        await client.RegisterAndConfirm(app);
        await client.CreateTask();

        var json = await client.GetStringAsync("/api/tasks");

        Assert.DoesNotContain("userId", json, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("", null, "title")]
    [InlineData("   ", null, "title")]
    [InlineData("Ok", "status-inventado", "status")]
    public async Task Dados_invalidos_sao_recusados(string title, string? status, string field)
    {
        var client = app.NewClient();
        await client.RegisterAndConfirm(app);

        var response = await client.Post("/api/tasks", new { title, status });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, (await response.Errors()).Keys);
    }

    [Fact]
    public async Task Titulo_com_mais_de_120_caracteres_e_recusado()
    {
        var client = app.NewClient();
        await client.RegisterAndConfirm(app);

        var response = await client.Post("/api/tasks", new { title = new string('a', 121) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Uma_pessoa_nao_ve_nem_mexe_nas_tarefas_da_outra()
    {
        var ana = app.NewClient();
        await ana.RegisterAndConfirm(app);
        var taskDaAna = await ana.CreateTask("Segredo da Ana");

        var bruno = app.NewClient();
        await bruno.RegisterAndConfirm(app);

        // Bruno não vê na lista
        Assert.Empty((await bruno.GetFromJsonAsync<List<TaskResponse>>("/api/tasks"))!);
        // Nem acessando direto pelo id: para ele, a tarefa "não existe"
        Assert.Equal(HttpStatusCode.NotFound, (await bruno.GetAsync($"/api/tasks/{taskDaAna.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bruno.Put($"/api/tasks/{taskDaAna.Id}", new { title = "invadido" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bruno.DeleteAsync($"/api/tasks/{taskDaAna.Id}")).StatusCode);

        // A tarefa da Ana continua intacta
        var stillThere = await ana.GetFromJsonAsync<TaskResponse>($"/api/tasks/{taskDaAna.Id}");
        Assert.Equal("Segredo da Ana", stillThere!.Title);
    }
}
