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
    .AddOptions<NotificationBehaviorOptions>()
    .BindConfiguration(NotificationBehaviorOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
        "通知失敗標記不可為空白。")
    .ValidateOnStart();
builder.Services
    .AddOptions<NotificationOptions>()
    .BindConfiguration(NotificationOptions.SectionName)
    .Validate(
        options =>
            string.Equals(
                options.Provider,
                NotificationOptions.DemoProvider,
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                options.Provider,
                NotificationOptions.QueuedProvider,
                StringComparison.OrdinalIgnoreCase),
        "通知供應商必須是 Demo 或 Queued。")
    .ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DemoNotificationGateway>();
builder.Services.AddScoped<QueuedNotificationGateway>();
builder.Services.AddScoped<INotificationGateway>(serviceProvider =>
{
    var notificationOptions = serviceProvider
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<NotificationOptions>>()
        .Value;

    if (string.Equals(
            notificationOptions.Provider,
            NotificationOptions.DemoProvider,
            StringComparison.OrdinalIgnoreCase))
    {
        return serviceProvider.GetRequiredService<DemoNotificationGateway>();
    }

    return serviceProvider.GetRequiredService<QueuedNotificationGateway>();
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
