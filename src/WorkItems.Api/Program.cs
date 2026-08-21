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
builder.Services.AddScoped<INotificationGateway>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var configuredProvider = configuration["Notification:Provider"];

    if (string.IsNullOrWhiteSpace(configuredProvider) ||
        string.Equals(configuredProvider, "Demo", StringComparison.OrdinalIgnoreCase))
    {
        return serviceProvider.GetRequiredService<DemoNotificationGateway>();
    }

    if (string.Equals(configuredProvider, "Queued", StringComparison.OrdinalIgnoreCase))
    {
        return serviceProvider.GetRequiredService<QueuedNotificationGateway>();
    }

    throw new InvalidOperationException($"不支援的通知 Provider：{configuredProvider}。");
});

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

/// <summary>
/// 提供整合測試建立 ASP.NET Core Host 的公開進入點。
/// </summary>
public partial class Program;
