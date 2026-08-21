using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkItems.Api;
using WorkItems.Api.Data;
using WorkItems.Api.Notifications;
using WorkItems.Api.Policies;
using WorkItems.Api.Ports;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<WorkItemsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("WorkItems")));
builder.Services
    .AddOptions<NotificationProviderOptions>()
    .BindConfiguration(NotificationProviderOptions.SectionName)
    .Validate(
        options =>
            string.Equals(
                options.Provider,
                NotificationProviderOptions.DemoProvider,
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                options.Provider,
                NotificationProviderOptions.QueuedProvider,
                StringComparison.OrdinalIgnoreCase),
        "通知供應端只能設定為 Demo 或 Queued。")
    .ValidateOnStart();
builder.Services
    .AddOptions<DemoNotificationOptions>()
    .BindConfiguration(DemoNotificationOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
        "通知失敗標記不可為空白。")
    .ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DemoNotificationGateway>();
builder.Services.AddScoped<QueuedNotificationGateway>();
builder.Services.AddScoped<IOverdueNotificationPort>(serviceProvider =>
{
    var provider = serviceProvider
        .GetRequiredService<IOptions<NotificationProviderOptions>>()
        .Value
        .Provider;

    return string.Equals(
        provider,
        NotificationProviderOptions.QueuedProvider,
        StringComparison.OrdinalIgnoreCase)
        ? serviceProvider.GetRequiredService<QueuedNotificationGateway>()
        : serviceProvider.GetRequiredService<DemoNotificationGateway>();
});
builder.Services.AddSingleton<ServiceLevelEscalationPolicy>();
builder.Services.AddSingleton<AssignmentManagementEscalationPolicy>();
builder.Services.AddScoped<OverdueWorkItemProcessor>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
    await database.Database.EnsureCreatedAsync();
}

app.MapControllers();
app.Run();

/// <summary>
/// 提供整合測試建立 ASP.NET Core Host 的公開進入點。
/// </summary>
public partial class Program;
