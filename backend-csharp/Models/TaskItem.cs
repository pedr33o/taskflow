using System.Text.Json.Serialization;

namespace backend_csharp.Models;

// Representa uma tarefa salva no banco de dados.
public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = TaskStatuses.Pending;
    public DateOnly? DueDate { get; set; }
    public string Tag { get; set; } = "Geral";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Dono da tarefa. Fica fora do JSON: o frontend não precisa (nem deve) mexer nisso.
    [JsonIgnore]
    public string UserId { get; set; } = "";
}

// Dados que o frontend envia para criar ou editar uma tarefa.
// Id, CreatedAt e UserId ficam de fora porque quem decide esses valores é o servidor.
public record TaskInput(
    string Title,
    string? Description,
    string? Status,
    DateOnly? DueDate,
    string? Tag);

// Os únicos status aceitos (os mesmos do types.ts do frontend).
public static class TaskStatuses
{
    public const string Pending = "pending";
    public const string InProgress = "in-progress";
    public const string Completed = "completed";

    public static readonly string[] All = [Pending, InProgress, Completed];
}
