using DevPilot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WireMock.Server;

namespace DevPilot.Tests.Integration.Fixtures;

public class IntegrationTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("devpilot_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    public WireMockServer WireMock { get; } = WireMockServer.Start();
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                var dbDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (dbDescriptor != null) services.Remove(dbDescriptor);

                services.AddDbContext<AppDbContext>(opts =>
                    opts.UseNpgsql(_postgres.GetConnectionString()));

                services.Configure<Microsoft.Extensions.Http.HttpClientFactoryOptions>("anthropic", opts =>
                    opts.HttpClientActions.Add(c => c.BaseAddress = new Uri(WireMock.Url!)));

                services.Configure<Microsoft.Extensions.Http.HttpClientFactoryOptions>("github", opts =>
                    opts.HttpClientActions.Add(c => c.BaseAddress = new Uri(WireMock.Url!)));
            });

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["GitHub:AppId"] = "12345",
                    ["GitHub:PrivateKeyPem"] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("placeholder")),
                    ["GitHub:WebhookSecret"] = "test-secret",
                    ["GitHub:InstallationId"] = "67890",
                    ["Anthropic:ApiKey"] = "sk-ant-test",
                    ["Anthropic:Model"] = "claude-sonnet-4-6",
                    ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString()
                });
            });
        });

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        Client = Factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        WireMock.Stop();
        await Factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
