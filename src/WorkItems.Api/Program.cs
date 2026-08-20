using Microsoft.EntityFrameworkCore;
using WorkItems.Api;
using WorkItems.Api.Data;
using WorkItems.Api.EscalationRules;
using WorkItems.Api.Notifications;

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
builder.Services.AddScoped<INotificationGateway, DemoNotificationGateway>();
builder.Services.AddScoped<IWorkItemEscalationRule, HighPriorityEscalationRule>();
builder.Services.AddScoped<IWorkItemEscalationRule, PriorityIndependentEscalationRule>();
builder.Services.AddScoped<IWorkItemEscalationRule, UnassignedWorkItemEscalationRule>();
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
