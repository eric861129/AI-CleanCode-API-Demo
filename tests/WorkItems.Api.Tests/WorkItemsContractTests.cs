using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class WorkItemsContractTests
{
    [Fact]
    public async Task Create_ReturnsStableContractAndUsesConfiguredClock()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var dueAtUtc = factory.UtcNow.AddDays(2);

        using var response = await client.PostAsJsonAsync(
            "/api/work-items",
            new
            {
                title = "準備系列行為基準",
                priority = "High",
                dueAtUtc
            },
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(
            ["assignee", "createdAtUtc", "dueAtUtc", "id", "priority", "status", "title"],
            json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal("準備系列行為基準", json.RootElement.GetProperty("title").GetString());
        Assert.Equal("High", json.RootElement.GetProperty("priority").GetString());
        Assert.Equal("Open", json.RootElement.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("assignee").ValueKind);
        Assert.Equal(factory.UtcNow, json.RootElement.GetProperty("createdAtUtc").GetDateTimeOffset());
        Assert.Equal(dueAtUtc, json.RootElement.GetProperty("dueAtUtc").GetDateTimeOffset());
    }

    [Fact]
    public async Task AssignAndComplete_PreserveSuccessAndNotFoundStatusCodes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = await CreateWorkItemAsync(client, factory.UtcNow.AddDays(1), cancellationToken);

        using var assignResponse = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/assignee",
            new { assignee = "developer@example.test" },
            cancellationToken);
        var assigned = await assignResponse.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        Assert.NotNull(assigned);
        Assert.Equal("developer@example.test", assigned.Assignee);

        using var completeResponse = await client.PutAsync(
            $"/api/work-items/{workItem.Id}/complete",
            null,
            cancellationToken);
        var completed = await completeResponse.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        Assert.NotNull(completed);
        Assert.Equal("Completed", completed.Status);

        var missingId = Guid.NewGuid();
        using var missingAssignResponse = await client.PutAsJsonAsync(
            $"/api/work-items/{missingId}/assignee",
            new { assignee = "developer@example.test" },
            cancellationToken);
        using var missingCompleteResponse = await client.PutAsync(
            $"/api/work-items/{missingId}/complete",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, missingAssignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingCompleteResponse.StatusCode);
    }

    [Fact]
    public async Task Reschedule_UpdatesOnlyDueAtAndReturnsStableContract()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var originalDueAtUtc = factory.UtcNow.AddDays(1);
        var rescheduledDueAtUtc = factory.UtcNow.AddDays(5);
        var workItem = await CreateWorkItemAsync(client, originalDueAtUtc, cancellationToken);

        using var assignResponse = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/assignee",
            new { assignee = "developer@example.test" },
            cancellationToken);
        var assigned = await assignResponse.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        Assert.NotNull(assigned);

        using var completeResponse = await client.PutAsync(
            $"/api/work-items/{workItem.Id}/complete",
            null,
            cancellationToken);
        var completed = await completeResponse.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        Assert.NotNull(completed);

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = rescheduledDueAtUtc },
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var rescheduled = JsonSerializer.Deserialize<WorkItemContract>(body, JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(rescheduled);
        Assert.Equal(
            ["assignee", "createdAtUtc", "dueAtUtc", "id", "priority", "status", "title"],
            json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(completed.Id, rescheduled.Id);
        Assert.Equal(completed.Title, rescheduled.Title);
        Assert.Equal(completed.Priority, rescheduled.Priority);
        Assert.Equal(completed.Status, rescheduled.Status);
        Assert.Equal(rescheduledDueAtUtc, rescheduled.DueAtUtc);
        Assert.Equal(completed.Assignee, rescheduled.Assignee);
        Assert.Equal(completed.CreatedAtUtc, rescheduled.CreatedAtUtc);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var persisted = await database.WorkItems
            .AsNoTracking()
            .SingleAsync(candidate => candidate.Id == workItem.Id, cancellationToken);

        Assert.Equal(completed.Title, persisted.Title);
        Assert.Equal(completed.Priority, persisted.Priority);
        Assert.Equal(completed.Status, persisted.Status);
        Assert.Equal(rescheduledDueAtUtc, persisted.DueAtUtc);
        Assert.Equal(completed.Assignee, persisted.Assignee);
        Assert.Equal(completed.CreatedAtUtc, persisted.CreatedAtUtc);
    }

    [Fact]
    public async Task Reschedule_PreservesValidationAndNotFoundContracts()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = await CreateWorkItemAsync(
            client,
            factory.UtcNow.AddDays(1),
            cancellationToken);

        using var invalidResponse = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = default(DateTimeOffset) },
            cancellationToken);
        var invalidBody = await invalidResponse.Content.ReadAsStringAsync(cancellationToken);
        using var invalidJson = JsonDocument.Parse(invalidBody);

        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal(
            "到期時間為必填欄位。",
            invalidJson.RootElement.GetProperty("errors").GetProperty("DueAtUtc")[0].GetString());

        using var missingResponse = await client.PutAsJsonAsync(
            $"/api/work-items/{Guid.NewGuid()}/due-at",
            new { dueAtUtc = factory.UtcNow.AddDays(2) },
            cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task Create_WhenInputIsInvalid_ReturnsStableValidationMessages()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/work-items",
            new
            {
                title = " ",
                priority = "Urgent",
                dueAtUtc = default(DateTimeOffset)
            },
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var errors = json.RootElement.GetProperty("errors");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("標題為必填欄位。", errors.GetProperty("Title")[0].GetString());
        Assert.Equal(
            "優先序只接受 Normal 或 High。",
            errors.GetProperty("Priority")[0].GetString());
        Assert.Equal("到期時間為必填欄位。", errors.GetProperty("DueAtUtc")[0].GetString());
    }

    private static async Task<WorkItemContract> CreateWorkItemAsync(
        HttpClient client,
        DateTimeOffset dueAtUtc,
        CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/work-items",
            new
            {
                title = "可指派與完成的項目",
                priority = "Normal",
                dueAtUtc
            },
            cancellationToken);
        var workItem = await response.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Assert.IsType<WorkItemContract>(workItem);
    }

    private sealed record WorkItemContract(
        Guid Id,
        string Title,
        string Priority,
        string Status,
        DateTimeOffset DueAtUtc,
        string? Assignee,
        DateTimeOffset CreatedAtUtc);
}
