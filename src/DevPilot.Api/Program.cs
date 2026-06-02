using System.Reflection;
using DevPilot.Application.Behaviors;
using DevPilot.Application.Commands;
using DevPilot.Application.Interfaces;
using DevPilot.Application.Notifications;
using DevPilot.Api.Endpoints;
using DevPilot.Api.Hubs;
using DevPilot.Api.Webhooks;
using DevPilot.Infrastructure.Extensions;
using DevPilot.Infrastructure.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(ReviewPullRequestCommand).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(typeof(ReviewPullRequestCommand).Assembly);

builder.Services.AddSignalR();

builder.Services.AddCors(opts => opts.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"])
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DevPilot API",
        Version = "v1",
        Description = "AI-powered code review assistant"
    });
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) c.IncludeXmlComments(xmlPath);
});

builder.Services.AddTransient<INotificationHandler<ReviewCompletedNotification>, ReviewCompletedNotificationHandler>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "DevPilot v1"));
}

app.UseCors();
app.UseRouting();

app.MapHub<ReviewHub>("/hubs/reviews");
app.MapWebhookEndpoints();
app.MapReviewEndpoints();

app.Run();

public partial class Program { }
