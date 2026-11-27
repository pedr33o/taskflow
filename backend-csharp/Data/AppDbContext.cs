using backend_csharp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace backend_csharp.Data;

// O DbContext é a "ponte" entre o C# e o banco de dados.
// Herdando de IdentityDbContext, ganhamos as tabelas de usuários (AspNetUsers etc.).
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // obrigatório: configura as tabelas do Identity

        modelBuilder.Entity<TaskItem>(task =>
        {
            // Cada tarefa pertence a um usuário. Se o usuário for excluído, as tarefas dele também são.
            task.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Índice: deixa rápida a busca "tarefas do usuário X"
            task.HasIndex(t => t.UserId);

            task.Property(t => t.Title).HasMaxLength(120);
            task.Property(t => t.Tag).HasMaxLength(30);

            // O SQLite não guarda o fuso horário: avisamos que CreatedAt está sempre em UTC.
            task.Property(t => t.CreatedAt)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });

        modelBuilder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(40);
    }
}
