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
        options => options.Provider is "Demo" or "Queued",
        "通知供應商只支援 Demo 或 Queued。")
    .ValidateOnStart();
builder.Services
    .AddOptions<DemoNotificationOptions>()
    .BindConfiguration(DemoNotificationOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
        "通知失敗標記不可為空白。")
    .ValidateOnStart();
builder.Services
    .AddOptions<QueuedNotificationOptions>()
    .BindConfiguration(QueuedNotificationOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.FailureTitleMarker),
        "通知失敗標記不可為空白。")
    .ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<
        Microsoft.Extensions.Options.IOptions<DemoNotificationOptions>>().Value;

    return new DemoNotificationGateway(options.FailureTitleMarker);
});
builder.Services.AddScoped(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<
        Microsoft.Extensions.Options.IOptions<QueuedNotificationOptions>>().Value;

    return new QueuedNotificationGateway(options.FailureTitleMarker);
});
builder.Services.AddScoped<IWorkItemNotificationSender>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<
        Microsoft.Extensions.Options.IOptions<NotificationOptions>>().Value;

    return options.Provider switch
    {
        "Demo" => serviceProvider.GetRequiredService<DemoNotificationGateway>(),
        "Queued" => serviceProvider.GetRequiredService<QueuedNotificationGateway>(),
        _ => throw new InvalidOperationException(
            $"不支援的通知供應商設定：'{options.Provider}'。")
    };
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
