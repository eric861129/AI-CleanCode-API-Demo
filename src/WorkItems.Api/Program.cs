using Microsoft.EntityFrameworkCore;
using WorkItems.Api;
using WorkItems.Api.Data;
using WorkItems.Api.Notifications;
using WorkItems.Api.Policies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<WorkItemsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("WorkItems")));
builder.Services
    .AddOptions<NotificationOptions>()
    .BindConfiguration(NotificationOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
        "通知失敗標記不可為空白。")
    .ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<INotificationGateway>(serviceProvider =>
    CreateNotificationGateway(
        serviceProvider,
        serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<NotificationOptions>>()
            .Value
            .Provider));
builder.Services.AddScoped<IOverdueNotificationGateway>(serviceProvider =>
    serviceProvider.GetRequiredService<INotificationGateway>());
builder.Services.AddScoped<IEscalationNotificationGateway>(serviceProvider =>
    serviceProvider.GetRequiredService<INotificationGateway>());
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

static INotificationGateway CreateNotificationGateway(
    IServiceProvider serviceProvider,
    string? providerName)
{
    if (string.IsNullOrWhiteSpace(providerName) ||
        providerName.Equals("Demo", StringComparison.OrdinalIgnoreCase))
    {
        return ActivatorUtilities.CreateInstance<DemoNotificationGateway>(serviceProvider);
    }

    if (providerName.Equals("Queued", StringComparison.OrdinalIgnoreCase))
    {
        return ActivatorUtilities.CreateInstance<QueuedNotificationGateway>(serviceProvider);
    }

    throw new InvalidOperationException($"不支援的通知供應商：{providerName}");
}

/// <summary>
/// 提供整合測試建立 ASP.NET Core Host 的公開進入點。
/// </summary>
public partial class Program;
