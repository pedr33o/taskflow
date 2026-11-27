using System.Security.Claims;
using backend_csharp.Data;
using backend_csharp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend_csharp.Tasks;

// Rotas de tarefas. Todas exigem login e só enxergam as tarefas do usuário logado.
public static class TaskEndpoints
{
    public static void MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var tasks = app.MapGroup("/api/tasks").RequireAuthorization();

        // GET /api/tasks -> lista as tarefas do usuário, das mais novas para as mais antigas
        tasks.MapGet("/", async (ClaimsPrincipal user, UserManager<AppUser> users, AppDbContext db) =>
        {
            var userId = users.GetUserId(user);
            return await db.Tasks
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
                .ToListAsync();
        });

        // GET /api/tasks/{id} -> busca uma tarefa (404 se não existir ou for de outra pessoa)
        tasks.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, UserManager<AppUser> users, AppDbContext db) =>
            await FindOwned(db, id, users.GetUserId(user)) is { } task ? Results.Ok(task) : Results.NotFound());

        // POST /api/tasks -> cria uma tarefa para o usuário logado
        tasks.MapPost("/", async (TaskInput input, ClaimsPrincipal user, UserManager<AppUser> users, AppDbContext db) =>
        {
            var errors = Validate(input);
            if (errors is not null) return Results.ValidationProblem(errors);

            var task = new TaskItem { UserId = users.GetUserId(user)! };
            Apply(task, input);
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            return Results.Created($"/api/tasks/{task.Id}", task);
        });

        // PUT /api/tasks/{id} -> edita uma tarefa do usuário
        tasks.MapPut("/{id:int}", async (int id, TaskInput input, ClaimsPrincipal user, UserManager<AppUser> users, AppDbContext db) =>
        {
            var task = await FindOwned(db, id, users.GetUserId(user));
            if (task is null) return Results.NotFound();

            var errors = Validate(input);
            if (errors is not null) return Results.ValidationProblem(errors);

            Apply(task, input);
            await db.SaveChangesAsync();
            return Results.Ok(task);
        });

        // DELETE /api/tasks/{id} -> exclui uma tarefa do usuário
        tasks.MapDelete("/{id:int}", async (int id, ClaimsPrincipal user, UserManager<AppUser> users, AppDbContext db) =>
        {
            var task = await FindOwned(db, id, users.GetUserId(user));
            if (task is null) return Results.NotFound();

            db.Tasks.Remove(task);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    // Busca a tarefa só se ela for do usuário. Tarefa de outra pessoa = "não existe" (404).
    private static Task<TaskItem?> FindOwned(AppDbContext db, int id, string? userId) =>
        db.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

    // Confere se os dados recebidos são válidos. Devolve null quando está tudo certo.
    private static Dictionary<string, string[]>? Validate(TaskInput input)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(input.Title))
            errors["title"] = ["O título é obrigatório."];
        else if (input.Title.Trim().Length > 120)
            errors["title"] = ["O título pode ter no máximo 120 caracteres."];
        if (input.Tag is { Length: > 30 })
            errors["tag"] = ["A tag pode ter no máximo 30 caracteres."];
        if (input.Status is not null && !TaskStatuses.All.Contains(input.Status))
            errors["status"] = [$"Status inválido. Use: {string.Join(", ", TaskStatuses.All)}."];
        return errors.Count > 0 ? errors : null;
    }

    // Copia os dados recebidos para a tarefa, preenchendo os valores padrão.
    private static void Apply(TaskItem task, TaskInput input)
    {
        task.Title = input.Title.Trim();
        task.Description = input.Description?.Trim() ?? "";
        task.Status = input.Status ?? TaskStatuses.Pending;
        task.DueDate = input.DueDate;
        task.Tag = string.IsNullOrWhiteSpace(input.Tag) ? "Geral" : input.Tag.Trim();
    }
}
