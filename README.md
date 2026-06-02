# DevPilot — AI-Powered Code Review Assistant

An ASP.NET Core 9 web service that uses Claude AI to perform structured code reviews on GitHub pull requests, with a React frontend and an MCP server for deep repository context.

---

## Architecture

```
                        ┌──────────────────────────────────────┐
                        │           GitHub App                 │
                        │  (Webhook: pull_request events)      │
                        └────────────────┬─────────────────────┘
                                         │ POST /webhooks/github
                                         ▼
                        ┌──────────────────────────────────────┐
                        │         DevPilot.Api                 │
                        │  ┌────────────────────────────────┐  │
                        │  │  HMAC-SHA256 Signature Check   │  │
                        │  │  → IReviewQueue (Channel<T>)   │  │
                        │  └────────────────┬───────────────┘  │
                        │  POST /reviews/upload (UI)           │
                        └────────────────┬─────────────────────┘
                                         │
                                         ▼
                        ┌──────────────────────────────────────┐
                        │      ReviewWorkerService             │
                        │  (BackgroundService + Semaphore(3))  │
                        │         MediatR Pipeline             │
                        │  ValidationBehavior                  │
                        │  LoggingBehavior                     │
                        │  IdempotencyBehavior                 │
                        └────────────────┬─────────────────────┘
                                         │
                       ┌─────────────────┴──────────────────┐
                       │                                    │
                       ▼                                    ▼
         ┌─────────────────────────┐       ┌────────────────────────────┐
         │   IGitHubApi (Refit)    │       │  DevPilot.McpServer        │
         │   Fetch PR diff files   │◄──────│  read_file / list_files    │
         │   Post review comment   │       │  file_history / issues     │
         └─────────────────────────┘       │  get_coding_conventions    │
                                           └────────────────────────────┘
                       │
                       ▼
         ┌─────────────────────────┐
         │  IAnthropicReviewService│
         │  /v1/messages + tools   │
         │  Polly: Retry + CB      │
         └────────────┬────────────┘
                      │ ReviewResult (summary, score, findings)
                      ▼
         ┌─────────────────────────┐
         │    PostgreSQL (EF Core) │
         │  Reviews, Findings,     │
         │  RepositoryConfigs      │
         └────────────┬────────────┘
                      │
                      ▼
         ┌─────────────────────────┐          ┌─────────────────────────┐
         │  SignalR Hub            │─────────►│   React Frontend        │
         │  ReviewCompleted event  │          │  ReviewListPage         │
         └─────────────────────────┘          │  ReviewDetailPage       │
                                              │  UploadPage             │
         ┌─────────────────────────┐          └─────────────────────────┘
         │   GitHub PR Comment     │
         │  (AutoComment=true)     │
         └─────────────────────────┘
```

---

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| .NET SDK | 9.0+ | https://dotnet.microsoft.com/download |
| Node.js | 20 LTS | https://nodejs.org |
| Docker Desktop | Latest | Includes Docker Compose |
| GitHub App | — | See GitHub App Setup below |
| Anthropic API key | — | https://console.anthropic.com |

---

## Local Setup

### 1. Clone and configure secrets

```bash
git clone https://github.com/your-org/devpilot.git
cd devpilot
cp .env.example .env
# Edit .env with your GitHub App and Anthropic credentials
```

### 2. Start infrastructure (PostgreSQL)

```bash
docker compose up postgres -d
```

### 3. Run the API

```bash
dotnet run --project src/DevPilot.Api
# API: http://localhost:8080
# Swagger: http://localhost:8080/swagger
```

### 4. Run the MCP Server (for Claude Code integration)

```bash
dotnet run --project src/DevPilot.McpServer
```

### 5. Run the frontend

```bash
cd frontend
npm install
npm run dev
# UI: http://localhost:5173
```

### 6. Full Docker Compose stack

```bash
docker compose up --build
```

| Service | URL |
|---------|-----|
| API | http://localhost:8080 |
| Swagger | http://localhost:8080/swagger |
| Frontend (prod) | http://localhost:3000 |
| Frontend (dev) | http://localhost:5173 |
| MCP Server | http://localhost:8090/mcp |

---

## Running Tests

```bash
# Unit tests
dotnet test tests/DevPilot.Tests.Unit

# Integration tests (requires Docker Desktop for Testcontainers)
dotnet test tests/DevPilot.Tests.Integration

# All tests
dotnet test

# Frontend tests
cd frontend && npm test

# Generate TypeScript types from OpenAPI (start API first)
cd frontend && npm run generate:types
```

---

## GitHub App Setup

1. Go to **GitHub Settings → Developer Settings → GitHub Apps → New GitHub App**.
2. Set permissions: **Pull requests** (Read & Write), **Contents** (Read), **Issues** (Read).
3. Subscribe to: `pull_request` webhook event.
4. Set webhook URL to `https://{your-domain}/webhooks/github`.
5. Generate and download a private key.
6. Base64-encode the PEM:
   ```bash
   base64 -w 0 your-app.private-key.pem
   ```
7. Install the app on the target repository.
8. Note the Installation ID from the app install URL.

---

## Connect MCP Server to Claude Code

The `.mcp.json` in the repo root is pre-configured for stdio mode:

```json
{
  "mcpServers": {
    "devpilot": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "src/DevPilot.McpServer/DevPilot.McpServer.csproj"],
      "env": { "ASPNETCORE_ENVIRONMENT": "Development" }
    }
  }
}
```

For production HTTP/SSE mode, point to `http://your-mcp-server:8090/mcp`.

---

## Environment Variable Reference

| Variable | Description | Where to Get |
|----------|-------------|--------------|
| `GITHUB_APP_ID` | Numeric GitHub App ID | GitHub App settings page |
| `GITHUB_PRIVATE_KEY_PEM` | base64-encoded RSA private key PEM | `base64 -w 0 key.pem` |
| `GITHUB_WEBHOOK_SECRET` | HMAC secret for webhook signatures | Set when creating the webhook |
| `GITHUB_INSTALLATION_ID` | Installation ID for the target org/repo | `.../installations/{ID}` in the URL |
| `ANTHROPIC_API_KEY` | Anthropic API key (`sk-ant-...`) | console.anthropic.com |
| `ANTHROPIC_MODEL` | Model override (default: `claude-sonnet-4-6`) | Anthropic docs |

Use double-underscore notation for nested config in environment variables:

```bash
GitHub__AppId=12345
Anthropic__ApiKey=sk-ant-...
ConnectionStrings__DefaultConnection=Host=localhost;...
```

---

## API Documentation

- **Swagger UI**: http://localhost:8080/swagger
- **OpenAPI spec**: http://localhost:8080/swagger/v1/swagger.json

### Key Endpoints

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/webhooks/github` | Receive GitHub pull_request events |
| `POST` | `/reviews/upload` | Upload `.diff`/`.patch` for manual review |
| `GET`  | `/reviews` | List recent reviews (paginated) |
| `GET`  | `/reviews/{id}` | Get review by ID with findings |

### SignalR Hub

Connect to `/hubs/reviews`:
- `ReviewCompleted` — fires when a review finishes
- `ReviewListUpdated` — fires on any state change

---

## Project Structure

```
devpilot/
├── src/
│   ├── DevPilot.Api/               # ASP.NET Core 9 minimal API, Swagger, SignalR
│   ├── DevPilot.Application/       # MediatR commands, handlers, DTOs, pipeline behaviors
│   ├── DevPilot.Domain/            # Entities, enums, domain exceptions
│   ├── DevPilot.Infrastructure/    # EF Core, Refit, Anthropic client, Polly, queue
│   └── DevPilot.McpServer/         # MCP server with 5 GitHub tools (stdio + SSE)
├── frontend/                       # React 18 + TypeScript + Vite + Tailwind + shadcn/ui
├── tests/
│   ├── DevPilot.Tests.Unit/        # xUnit + FluentAssertions + Moq
│   └── DevPilot.Tests.Integration/ # WebApplicationFactory + WireMock + Testcontainers
├── docker-compose.yml
├── docker-compose.override.yml
├── .mcp.json                       # Claude Code MCP configuration
└── README.md
```
