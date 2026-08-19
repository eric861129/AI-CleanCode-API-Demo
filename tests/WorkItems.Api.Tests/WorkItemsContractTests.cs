using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
    public async Task Reschedule_UpdatesOnlyDueAtUtcForCompletedWorkItem()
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
        using var completeResponse = await client.PutAsync(
            $"/api/work-items/{workItem.Id}/complete",
            null,
            cancellationToken);

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = rescheduledDueAtUtc },
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var rescheduled = JsonSerializer.Deserialize<WorkItemContract>(
            body,
            JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            ["assignee", "createdAtUtc", "dueAtUtc", "id", "priority", "status", "title"],
            json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.NotNull(rescheduled);
        Assert.Equal(workItem.Id, rescheduled.Id);
        Assert.Equal(workItem.Title, rescheduled.Title);
        Assert.Equal(workItem.Priority, rescheduled.Priority);
        Assert.Equal("Completed", rescheduled.Status);
        Assert.Equal(rescheduledDueAtUtc, rescheduled.DueAtUtc);
        Assert.Equal("developer@example.test", rescheduled.Assignee);
        Assert.Equal(workItem.CreatedAtUtc, rescheduled.CreatedAtUtc);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task Reschedule_WhenDueAtUtcIsDefault_ReturnsStableValidationProblem()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = await CreateWorkItemAsync(
            client,
            factory.UtcNow.AddDays(1),
            cancellationToken);

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = default(DateTimeOffset) },
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var errors = json.RootElement.GetProperty("errors");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(
            ["DueAtUtc"],
            errors.EnumerateObject().Select(property => property.Name).ToArray());
        Assert.Equal("到期時間為必填欄位。", errors.GetProperty("DueAtUtc")[0].GetString());
    }

    [Fact]
    public async Task Reschedule_WhenWorkItemDoesNotExist_ReturnsNotFound()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{Guid.NewGuid()}/due-at",
            new { dueAtUtc = factory.UtcNow.AddDays(1) },
            cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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
