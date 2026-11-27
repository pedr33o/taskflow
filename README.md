# TaskFlow

<!-- CI_BADGE -->
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-6-3178C6?logo=typescript&logoColor=white)
![SQLite](https://img.shields.io/badge/SQLite-EF%20Core-003B57?logo=sqlite&logoColor=white)
![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-green)

Gerenciador de tarefas pessoal **full stack**, com contas de usuário, confirmação de e-mail e foco em **segurança e privacidade (LGPD)**. Frontend em **React + TypeScript** e API em **ASP.NET Core (.NET 10)** com **Entity Framework + SQLite**, servidos em um único endereço.

## Destaques técnicos

- **Autenticação completa com ASP.NET Core Identity**: cadastro, confirmação de e-mail por código de 6 dígitos, login com cookie `HttpOnly`, recuperação e troca de senha, bloqueio após tentativas erradas.
- **Isolamento de dados por usuário**: cada rota de tarefas filtra pelo dono; acessar a tarefa de outra pessoa responde `404`.
- **Segurança**: limite de tentativas por IP (*rate limiting*), cabeçalhos `Content-Security-Policy`, `X-Frame-Options` e HSTS, respostas que não revelam quais e-mails têm conta.
- **LGPD**: aceite da política de privacidade, exportação dos dados em JSON e exclusão da conta.
- **28 testes de integração** (xUnit + `WebApplicationFactory`) cobrindo login, isolamento entre usuários, validações e segurança — rodando no **GitHub Actions** a cada push.
- **Migrations** do EF Core para evoluir o banco sem perder dados.
- **Minimal APIs** organizadas por assunto (`Auth/`, `Tasks/`) e frontend sem bibliotecas extras de estado.

## Funcionalidades

- Cadastro com confirmação de e-mail, login, logout e "esqueci minha senha"
- Criar, editar, concluir e excluir tarefas (salvas em banco de dados)
- Dashboard com resumo, progresso e tarefas recentes
- Busca, filtro por status e ordenação por data de criação ou prazo
- Página de tarefas concluídas
- Prazos atrasados destacados em vermelho
- Configurações: nome, troca de senha, baixar meus dados e excluir conta
- Layout responsivo (funciona no celular)

## Estrutura

```
taskflow/
├── .github/workflows/ci.yml     Build e testes automáticos a cada push
├── backend-csharp/              API + servidor do site (ASP.NET Core)
│   ├── Program.cs               Configuração: banco, login, segurança, rotas e site
│   ├── Auth/                    Rotas de conta (/api/auth) e mensagens em português
│   ├── Tasks/TaskEndpoints.cs   Rotas de tarefas (/api/tasks)
│   ├── Email/                   Envio de e-mail (SMTP) e modelos das mensagens
│   ├── Models/                  TaskItem e AppUser
│   ├── Data/AppDbContext.cs     Acesso ao banco (Entity Framework + SQLite)
│   ├── Migrations/              Histórico da estrutura do banco
│   └── wwwroot/                 Site React compilado (gerado pelo npm run build)
├── backend-csharp.Tests/        Testes de integração (xUnit)
└── frontend/                    Interface (React + Vite)
    └── src/
        ├── api.ts               Funções que chamam a API
        ├── App.tsx              Sessão, estado principal e navegação
        ├── pages/               Login, Dashboard, Tarefas e Configurações
        └── components/          Sidebar, modal, cards...
```

## Como rodar

Pré-requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/download) e [Node.js](https://nodejs.org/) 20+.

### Modo desenvolvimento (para programar)

Use **dois terminais**. O Vite atualiza a tela na hora quando você salva um arquivo e repassa as chamadas `/api` para o backend.

**Terminal 1 – backend:**

```bash
cd backend-csharp
dotnet run --launch-profile http
```

**Terminal 2 – frontend:**

```bash
cd frontend
npm install
npm run dev
```

Abra **http://localhost:5173**.

### Modo "app pronto" (um endereço só)

```bash
cd frontend
npm run build
cd ../backend-csharp
dotnet run --launch-profile http
```

O `npm run build` coloca o site dentro de `backend-csharp/wwwroot`, e o backend passa a servir tudo. Abra **http://localhost:5218**.

Na primeira execução o arquivo `taskflow.db` é criado vazio. É só criar uma conta.

## Testes automáticos

O projeto `backend-csharp.Tests` (xUnit) sobe a API inteira em memória, com um banco temporário e um "carteiro falso" que captura os e-mails, e testa:

- cadastro, confirmação de e-mail por código e login (inclusive bloqueio após 5 senhas erradas);
- que **uma pessoa nunca vê, edita ou exclui a tarefa de outra**;
- validação das tarefas, recuperação e troca de senha, exportação e exclusão de conta;
- limite de tentativas, cabeçalhos de segurança e cookie `HttpOnly`.

```bash
dotnet test
```

## Banco de dados

- Tudo fica no arquivo `backend-csharp/taskflow.db` (não vai para o Git).
- A estrutura das tabelas é controlada por **migrations** (pasta `Migrations`). Elas são aplicadas sozinhas quando a API inicia.
- Mudou um modelo (ex.: novo campo no `TaskItem`)? Crie uma migration nova:

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add NomeDaMudanca --project backend-csharp
```

## API

Todas as rotas de tarefas exigem login (cookie de sessão).

| Método | Rota                  | Descrição                          |
| ------ | --------------------- | ---------------------------------- |
| POST   | `/api/auth/register`  | Cria a conta e já entra            |
| POST   | `/api/auth/login`     | Entra                              |
| POST   | `/api/auth/logout`    | Sai                                |
| GET    | `/api/auth/me`        | Dados de quem está logado          |
| PUT    | `/api/auth/me`        | Muda o nome                        |
| DELETE | `/api/auth/me`        | Exclui a conta e as tarefas        |
| GET    | `/api/tasks`          | Lista as tarefas do usuário        |
| GET    | `/api/tasks/{id}`     | Busca uma tarefa                   |
| POST   | `/api/tasks`          | Cria uma tarefa                    |
| PUT    | `/api/tasks/{id}`     | Edita uma tarefa                   |
| DELETE | `/api/tasks/{id}`     | Exclui uma tarefa                  |

Exemplo de corpo para criar/editar tarefa:

```json
{
  "title": "Estudar C#",
  "description": "Minimal APIs",
  "status": "pending",
  "dueDate": "2026-11-25",
  "tag": "Estudos"
}
```

`status` aceita `pending`, `in-progress` ou `completed`. Só o `title` é obrigatório.

## E-mail (confirmação de conta e troca de senha)

Toda conta nova precisa confirmar o e-mail com um **código de 6 dígitos** antes de entrar. O mesmo vale para "Esqueci minha senha".

- **Sem configurar nada (modo desenvolvimento):** o e-mail não é enviado — ele aparece no **terminal do backend**, com o código.
- **Para enviar de verdade (Gmail):**
  1. Na conta Google que vai enviar, ative a **Verificação em duas etapas**.
  2. Crie uma **Senha de app** em https://myaccount.google.com/apppasswords (16 letras).
  3. Guarde os dados com o *user-secrets* (ficam fora do projeto e nunca vão para o Git):

```bash
cd backend-csharp
dotnet user-secrets set "Email:User" "seuemail@gmail.com"
dotnet user-secrets set "Email:Password" "a senha de app de 16 letras"
```

Em produção (servidor), use variáveis de ambiente: `Email__User`, `Email__Password` (e opcionalmente `Email__Host`, `Email__Port`, `Email__From`). Sem e-mail configurado, a API **não inicia** em produção.

## Segurança e privacidade

- Senhas guardadas com hash pelo **ASP.NET Core Identity** (nunca em texto puro).
- E-mail confirmado por código antes do primeiro acesso; códigos expiram em poucos minutos e só valem uma vez.
- Senha com no mínimo 8 caracteres, letra e número; 5 senhas erradas bloqueiam a conta por 5 minutos.
- Limite de **10 tentativas por minuto por IP** em login, cadastro, códigos e troca de senha.
- Sessão em cookie `HttpOnly` + `SameSite=Lax` (+ `Secure` em produção), válido por 14 dias. Trocar a senha derruba as outras sessões.
- Cabeçalhos de segurança: `Content-Security-Policy`, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`; HSTS + HTTPS em produção.
- Cada usuário só acessa as próprias tarefas (tarefa de outra pessoa responde 404).
- Mensagens de login/recuperação não revelam se um e-mail tem conta.
- **LGPD:** aceite da Política de Privacidade no cadastro; em Configurações a pessoa pode baixar todos os seus dados (JSON) e excluir a conta (pede a senha).
- Chaves de criptografia dos cookies em `backend-csharp/keys/` — **não** vão para o Git. No servidor, essa pasta deve ficar num disco persistente.
