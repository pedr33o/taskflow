using Microsoft.AspNetCore.Identity;

namespace backend_csharp.Models;

// Usuário do sistema. O IdentityUser já traz Id, Email, EmailConfirmed, senha (criptografada), etc.
// Aqui só adicionamos o nome que aparece no app e a data de criação da conta.
public class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// O que a API devolve sobre o usuário logado (nunca devolvemos a senha!)
public record UserDto(string Name, string Email)
{
    public static UserDto From(AppUser user) => new(user.DisplayName, user.Email ?? "");
}

// Dados recebidos pelas rotas de conta
public record RegisterInput(string Name, string Email, string Password);
public record LoginInput(string Email, string Password);
public record EmailInput(string Email);
public record ConfirmEmailInput(string Email, string Code);
public record ResetPasswordInput(string Email, string Code, string NewPassword);
public record ChangePasswordInput(string CurrentPassword, string NewPassword);
public record PasswordInput(string Password);
public record UpdateProfileInput(string Name);
