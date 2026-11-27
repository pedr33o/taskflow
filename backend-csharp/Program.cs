using System.Threading.RateLimiting;
using backend_csharp.Auth;
using backend_csharp.Data;
using backend_csharp.Email;
using backend_csharp.Models;
using backend_csharp.Tasks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Documentação automática da API (disponível em /openapi/v1.json no modo Development)
builder.Services.AddOpenApi();

// Banco de dados SQLite: tudo fica salvo no arquivo taskflow.db
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// ===== Chaves de criptografia dos cookies =====
// Ficam salvas na pasta "keys": assim reiniciar o servidor não desloga todo mundo.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "keys")))
    .SetApplicationName("TaskFlow");

// ===== Envio de e-mail =====
var emailOptions = builder.Configuration.GetSection("Email").Get<EmailOptions>() ?? new EmailOptions();
builder.Services.AddSingleton(emailOptions);
if (emailOptions.IsConfigured)
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
else if (builder.Environment.IsDevelopment())
    builder.Services.AddSingleton<IEmailSender, ConsoleEmailSender>(); // modo teste: código aparece no terminal
else
    throw new InvalidOperationException("Configure o envio de e-mail (seção \"Email\") antes de rodar em produção.");

// ===== Login =====
// O login funciona com um cookie seguro: depois de entrar, o navegador manda o cookie
// em toda requisição e a API sabe quem é o usuário.
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddAuthorization();

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true; // só entra quem confirmou o e-mail
        // Regras da senha: pelo menos 8 caracteres, com letra e número
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        // Bloqueia a conta por 5 minutos depois de 5 senhas erradas seguidas
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        // Códigos de confirmação e de troca de senha com 6 dígitos (enviados por e-mail)
        options.Tokens.EmailConfirmationTokenProvider = TokenOptions.DefaultEmailProvider;
        options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultEmailProvider;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<PortugueseIdentityErrorDescriber>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "taskflow.auth";
    options.Cookie.HttpOnly = true;               // o JavaScript não consegue ler o cookie
    options.Cookie.SameSite = SameSiteMode.Lax;   // outros sites não conseguem usar o cookie
    // Em produção o cookie só trafega por HTTPS (criptografado)
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;             // quem usa o app continua logado
    // É uma API: em vez de redirecionar para uma página de login, responde 401/403
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Se a senha mudar, as outras sessões abertas daquela conta caem em até 5 minutos
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(5));

// ===== Limite de tentativas =====
// Cada IP pode fazer no máximo 10 tentativas por minuto nas rotas de senha/código.
// Isso impede que alguém fique "chutando" senhas ou códigos.
// (O número pode ser mudado em "RateLimit:PermitLimit" — os testes automáticos usam isso.)
var authPermitLimit = builder.Configuration.GetValue("RateLimit:PermitLimit", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = authPermitLimit, Window = TimeSpan.FromMinutes(1) }));
    options.OnRejected = async (context, cancellationToken) =>
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { errors = new { rateLimit = new[] { "Muitas tentativas. Espere um minuto e tente de novo." } } },
            cancellationToken);
});

var app = builder.Build();

// Cria ou atualiza as tabelas do banco (aplica as migrations da pasta Migrations)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();              // avisa o navegador para usar sempre HTTPS
    app.UseHttpsRedirection();  // http:// vira https://
}

// Cabeçalhos de segurança em todas as respostas
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";        // o navegador não "adivinha" o tipo dos arquivos
    headers["X-Frame-Options"] = "DENY";                  // o site não pode ser aberto dentro de outro (anti-clickjacking)
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    // Só carrega scripts do próprio site (bloqueia scripts injetados) e as fontes do Google Fonts
    headers["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com; img-src 'self' data:; connect-src 'self'; " +
        "frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    await next();
});

// Entrega o site React (a pasta wwwroot é gerada pelo "npm run build" do frontend)
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api", () => new { message = "TaskFlow API funcionando!" });
app.MapAuthEndpoints();
app.MapTaskEndpoints();

// Rota /api que não existe -> 404 (em vez de devolver a página do React)
app.Map("/api/{**path}", () => Results.NotFound());

// Qualquer outro endereço -> página do React
app.MapFallbackToFile("index.html");

app.Run();

// Deixa a classe Program visível para o projeto de testes (backend-csharp.Tests)
public partial class Program;
