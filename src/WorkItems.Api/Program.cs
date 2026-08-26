using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkItems.Api;
using WorkItems.Api.Data;
using WorkItems.Api.Notifications;
using WorkItems.Api.Persistence;
using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Api.UseCases.OverdueProcessing;
using WorkItems.Api.UseCases.WorkItemLifecycle;
using WorkItems.ServiceLevel;
using WorkItems.SimulatedExternalNotificationSdk;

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
        options => options.Provider is "Demo" or "Queued" or "SimulatedExternalSdk",
        "通知供應商只支援 Demo、Queued 或 SimulatedExternalSdk。")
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
builder.Services
    .AddOptions<OverdueProcessingOptions>()
    .BindConfiguration(OverdueProcessingOptions.SectionName)
    .Validate(
        options => !options.Enabled || options.IntervalSeconds > 0,
        "啟用排程逾期處理時，執行間隔秒數必須大於零。")
    .ValidateOnStart();
builder.Services
    .AddOptions<NotificationRetryOptions>()
    .BindConfiguration(NotificationRetryOptions.SectionName)
    .Validate(
        options => !options.EnableExhaustion || options.MaximumAttempts > 0,
        "啟用通知重試耗盡行為時，最大嘗試次數必須大於零。")
    .ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DemoNotificationGateway>();
builder.Services.AddScoped<QueuedNotificationGateway>();
builder.Services.AddSingleton<SimulatedExternalNotificationClient>();
builder.Services.AddScoped<SimulatedExternalNotificationSender>();
builder.Services.AddScoped<IWorkItemNotificationSender>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<
        Microsoft.Extensions.Options.IOptions<NotificationOptions>>().Value;

    return options.Provider switch
    {
        "Demo" => serviceProvider.GetRequiredService<DemoNotificationGateway>(),
        "Queued" => serviceProvider.GetRequiredService<QueuedNotificationGateway>(),
        "SimulatedExternalSdk" =>
            serviceProvider.GetRequiredService<SimulatedExternalNotificationSender>(),
        _ => throw new InvalidOperationException(
            $"不支援的通知供應商設定：'{options.Provider}'。")
    };
});
builder.Services.AddSingleton<ServiceLevelEscalationPolicy>();
builder.Services.AddSingleton<AssignmentManagementEscalationPolicy>();
builder.Services.AddSingleton(serviceProvider =>
    new NotificationDispatchPolicy(
        serviceProvider.GetRequiredService<IOptions<NotificationRetryOptions>>().Value));
builder.Services.AddScoped<INotificationOutboxDispatcher, EfCoreNotificationOutboxDispatcher>();
builder.Services.AddScoped<
    IOverdueNotificationRetryScheduler,
    EfCoreOverdueNotificationRetryScheduler>();
builder.Services.AddScoped<IOverdueWorkItemMarker, EfCoreOverdueWorkItemMarker>();
builder.Services.AddScoped<IOverdueWorkItemProcessor, OverdueWorkItemProcessor>();
builder.Services.AddHostedService<OverdueProcessingWorker>();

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
