using System.Net.Http.Json;
using System.Text.Json;

namespace backend_csharp.Tests.Infra;

// Formatos que a API devolve (iguais aos do frontend)
public record UserResponse(string Name, string Email);
public record TaskResponse(int Id, string Title, string Description, string Status, DateOnly? DueDate, string Tag, DateTime CreatedAt);

// Atalhos para os testes ficarem curtos e fáceis de ler
public static class Api
{
    public const string StrongPassword = "senhaForte123";

    public static string NewEmail() => $"teste-{Guid.NewGuid():N}@example.com";

    public static Task<HttpResponseMessage> Post(this HttpClient client, string path, object? body = null) =>
        client.PostAsJsonAsync(path, body ?? new { });

    public static Task<HttpResponseMessage> Put(this HttpClient client, string path, object body) =>
        client.PutAsJsonAsync(path, body);

    // Cria a conta e confirma o e-mail com o código recebido. O cliente termina logado.
    public static async Task<string> RegisterAndConfirm(this HttpClient client, TestApp app, string? email = null, string password = StrongPassword)
    {
        email ??= NewEmail();
        var register = await client.Post("/api/auth/register", new { name = "Pessoa Teste", email, password });
        register.EnsureSuccessStatusCode();

        var confirm = await client.Post("/api/auth/confirm-email", new { email, code = app.Emails.LastCodeFor(email) });
        confirm.EnsureSuccessStatusCode();
        return email;
    }

    public static async Task<TaskResponse> CreateTask(this HttpClient client, string title = "Tarefa de teste")
    {
        var response = await client.Post("/api/tasks", new { title, tag = "Teste" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>())!;
    }

    // Lê os erros no formato { errors: { campo: ["mensagem"] } }
    public static async Task<Dictionary<string, string[]>> Errors(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }

    // Um navegador novo (sem cookie de login)
    public static HttpClient NewClient(this TestApp app) => app.CreateClient();
}
