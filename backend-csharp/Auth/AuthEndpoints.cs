using System.Security.Claims;
using System.Text.Json;
using backend_csharp.Data;
using backend_csharp.Email;
using backend_csharp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend_csharp.Auth;

// Rotas de conta. Todas começam com /api/auth
public static class AuthEndpoints
{
    // Nome da regra de limite de tentativas (configurada no Program.cs)
    public const string RateLimitPolicy = "auth";

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");

        // Rotas "sensíveis" (senha e códigos): com limite de tentativas por IP
        var limited = auth.MapGroup("").RequireRateLimiting(RateLimitPolicy);

        // POST /api/auth/register -> cria a conta (ainda NÃO ativa) e envia o código por e-mail
        limited.MapPost("/register", async (RegisterInput input, UserManager<AppUser> users, IEmailSender email) =>
        {
            var name = input.Name?.Trim() ?? "";
            var address = input.Email?.Trim() ?? "";
            if (name.Length is 0 or > 40)
                return Error("name", "Informe seu nome (até 40 caracteres).");

            var user = new AppUser { UserName = address, Email = address, DisplayName = name };
            var result = await users.CreateAsync(user, input.Password ?? "");
            if (!result.Succeeded)
                return Error("register", result.Errors.Select(e => e.Description).Distinct().ToArray());

            await SendConfirmationCode(user, users, email);
            return Results.Ok(new { needsConfirmation = true, email = user.Email });
        });

        // POST /api/auth/confirm-email -> confere o código recebido, ativa a conta e já entra
        limited.MapPost("/confirm-email", async (ConfirmEmailInput input, UserManager<AppUser> users, SignInManager<AppUser> signIn) =>
        {
            var user = await users.FindByEmailAsync(input.Email?.Trim() ?? "");
            // Conta já confirmada também é recusada: esta rota NUNCA pode fazer login sem conferir o código
            // (senão bastaria saber o e-mail de alguém para entrar na conta dessa pessoa).
            if (user is null || user.EmailConfirmed) return InvalidCode();

            var result = await users.ConfirmEmailAsync(user, input.Code?.Trim() ?? "");
            if (!result.Succeeded) return InvalidCode();

            await signIn.SignInAsync(user, isPersistent: true);
            return Results.Ok(UserDto.From(user));
        });

        // POST /api/auth/resend-code -> manda um novo código de confirmação
        limited.MapPost("/resend-code", async (EmailInput input, UserManager<AppUser> users, IEmailSender email) =>
        {
            var user = await users.FindByEmailAsync(input.Email?.Trim() ?? "");
            if (user is { EmailConfirmed: false })
                await SendConfirmationCode(user, users, email);
            // Sempre a mesma resposta: assim ninguém descobre quais e-mails têm conta
            return Results.NoContent();
        });

        // POST /api/auth/login -> confere e-mail e senha e cria o cookie de sessão
        limited.MapPost("/login", async (LoginInput input, UserManager<AppUser> users, SignInManager<AppUser> signIn, IEmailSender email) =>
        {
            var user = await users.FindByEmailAsync(input.Email?.Trim() ?? "");
            if (user is null) return InvalidLogin();

            // Conta ainda não confirmada: só avisa se a senha estiver certa (e manda um código novo)
            if (!user.EmailConfirmed)
            {
                if (!await users.CheckPasswordAsync(user, input.Password ?? "")) return InvalidLogin();
                await SendConfirmationCode(user, users, email);
                return Error("emailNotConfirmed", "Confirme seu e-mail para entrar. Enviamos um novo código.");
            }

            // lockoutOnFailure: depois de várias senhas erradas, a conta fica bloqueada por alguns minutos
            var result = await signIn.PasswordSignInAsync(user, input.Password ?? "", isPersistent: true, lockoutOnFailure: true);
            if (result.IsLockedOut)
                return Error("login", "Muitas tentativas erradas. Espere alguns minutos e tente de novo.");
            if (!result.Succeeded) return InvalidLogin();

            return Results.Ok(UserDto.From(user));
        });

        // POST /api/auth/forgot-password -> manda um código para trocar a senha
        limited.MapPost("/forgot-password", async (EmailInput input, UserManager<AppUser> users, IEmailSender email) =>
        {
            var user = await users.FindByEmailAsync(input.Email?.Trim() ?? "");
            if (user is not null)
            {
                var code = await users.GeneratePasswordResetTokenAsync(user);
                var (subject, html, text) = EmailTemplates.PasswordResetCode(user.DisplayName, code);
                await email.SendAsync(user.Email!, subject, html, text);
            }
            return Results.NoContent(); // mesma resposta exista a conta ou não
        });

        // POST /api/auth/reset-password -> troca a senha usando o código do e-mail e já entra
        limited.MapPost("/reset-password", async (ResetPasswordInput input, UserManager<AppUser> users, SignInManager<AppUser> signIn) =>
        {
            var user = await users.FindByEmailAsync(input.Email?.Trim() ?? "");
            if (user is null) return InvalidCode();

            var result = await users.ResetPasswordAsync(user, input.Code?.Trim() ?? "", input.NewPassword ?? "");
            if (!result.Succeeded)
                return Error("reset", result.Errors.Select(e => e.Description).Distinct().ToArray());

            // Quem recebeu o código provou que é dono do e-mail
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await users.UpdateAsync(user);
            }
            await users.ResetAccessFailedCountAsync(user);
            await users.SetLockoutEndDateAsync(user, null);

            await signIn.SignInAsync(user, isPersistent: true);
            return Results.Ok(UserDto.From(user));
        });

        // POST /api/auth/logout -> apaga o cookie de sessão
        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        // ===== Rotas que exigem estar logado =====
        var me = auth.MapGroup("/me").RequireAuthorization();

        // GET /api/auth/me -> quem está logado?
        me.MapGet("/", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user ? Results.Ok(UserDto.From(user)) : Results.Unauthorized());

        // PUT /api/auth/me -> muda o nome
        me.MapPut("/", async (UpdateProfileInput input, ClaimsPrincipal principal, UserManager<AppUser> users) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null) return Results.Unauthorized();

            var name = input.Name?.Trim() ?? "";
            if (name.Length is 0 or > 40) return Error("name", "Informe seu nome (até 40 caracteres).");

            user.DisplayName = name;
            await users.UpdateAsync(user);
            return Results.Ok(UserDto.From(user));
        });

        // POST /api/auth/me/password -> troca a senha (pede a senha atual)
        me.MapPost("/password", async (ChangePasswordInput input, ClaimsPrincipal principal, UserManager<AppUser> users, SignInManager<AppUser> signIn) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null) return Results.Unauthorized();

            var result = await users.ChangePasswordAsync(user, input.CurrentPassword ?? "", input.NewPassword ?? "");
            if (!result.Succeeded)
                return Error("password", result.Errors.Select(e => e.Description).Distinct().ToArray());

            await signIn.RefreshSignInAsync(user); // renova o cookie com os dados novos
            return Results.NoContent();
        }).RequireRateLimiting(RateLimitPolicy);

        // GET /api/auth/me/export -> baixa todos os dados da pessoa (direito garantido pela LGPD)
        me.MapGet("/export", async (ClaimsPrincipal principal, UserManager<AppUser> users, AppDbContext db) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null) return Results.Unauthorized();

            var tasks = await db.Tasks.Where(t => t.UserId == user.Id).OrderBy(t => t.CreatedAt).ToListAsync();
            var data = new
            {
                exportedAt = DateTime.UtcNow,
                account = new { name = user.DisplayName, email = user.Email, createdAt = user.CreatedAt },
                tasks,
            };
            var json = JsonSerializer.SerializeToUtf8Bytes(data, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
            return Results.File(json, "application/json", "taskflow-meus-dados.json");
        });

        // POST /api/auth/me/delete -> exclui a conta e todas as tarefas (pede a senha para confirmar)
        me.MapPost("/delete", async (PasswordInput input, ClaimsPrincipal principal, UserManager<AppUser> users, SignInManager<AppUser> signIn) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null) return Results.Unauthorized();

            if (!await users.CheckPasswordAsync(user, input.Password ?? ""))
                return Error("password", "Senha incorreta.");

            await users.DeleteAsync(user);
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).RequireRateLimiting(RateLimitPolicy);
    }

    private static async Task SendConfirmationCode(AppUser user, UserManager<AppUser> users, IEmailSender email)
    {
        var code = await users.GenerateEmailConfirmationTokenAsync(user);
        var (subject, html, text) = EmailTemplates.ConfirmationCode(user.DisplayName, code);
        await email.SendAsync(user.Email!, subject, html, text);
    }

    private static IResult Error(string field, params string[] messages) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = messages });

    // Mesma mensagem para "e-mail não existe" e "senha errada": assim ninguém descobre quais e-mails têm conta
    private static IResult InvalidLogin() => Error("login", "E-mail ou senha incorretos.");

    private static IResult InvalidCode() => Error("code", "Código inválido ou expirado. Peça um novo código.");
}
