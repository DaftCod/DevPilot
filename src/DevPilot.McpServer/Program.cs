using DevPilot.McpServer.Tools;
using ModelContextProtocol.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

builder.Services.AddHttpClient("github", client =>
{
    client.BaseAddress = new Uri("https://api.github.com");
    client.DefaultRequestHeaders.Add("User-Agent", "DevPilot-MCP/1.0");
    client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
});

builder.Services.AddSingleton<GitHubToolsService>();

var isDevelopment = builder.Environment.IsDevelopment();
var useStdio = builder.Configuration.GetValue("McpServer:UseStdio", isDevelopment);

if (useStdio)
{
    builder.Services.AddMcpServer().WithStdioServerTransport()
        .WithTools<GitHubTools>();
}
else
{
    builder.Services.AddMcpServer()
        .WithTools<GitHubTools>();
}

var app = builder.Build();

if (!useStdio)
{
    app.MapMcp("/mcp");
}

app.Run();
