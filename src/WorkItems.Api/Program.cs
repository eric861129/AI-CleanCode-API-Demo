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
    .AddOptions<DemoNotificationOptions>()
    .BindConfiguration(DemoNotificationOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
        "通知失敗標記不可為空白。")
    .ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DemoNotificationGateway>();
builder.Services.AddScoped<QueuedNotificationGateway>();
builder.Services.AddScoped<INotificationGateway>(services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var configuredProvider = configuration["Notification:Provider"]?.Trim();

    if (string.IsNullOrEmpty(configuredProvider) ||
        string.Equals(configuredProvider, "Demo", StringComparison.OrdinalIgnoreCase))
    {
        return services.GetRequiredService<DemoNotificationGateway>();
    }

    if (string.Equals(configuredProvider, "Queued", StringComparison.OrdinalIgnoreCase))
    {
        return services.GetRequiredService<QueuedNotificationGateway>();
    }

    throw new InvalidOperationException(
        $"不支援通知 Provider '{configuredProvider}'。可用值為 Demo、Queued。");
});
builder.Services.AddScoped<IOverdueNotificationSender>(services =>
    services.GetRequiredService<INotificationGateway>());
builder.Services.AddScoped<IEscalationNotificationSender>(services =>
    services.GetRequiredService<INotificationGateway>());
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
