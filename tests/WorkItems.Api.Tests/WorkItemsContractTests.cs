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
            ["assignee", "createdAtUtc", "dueAtUtc", "id", "kind", "priority", "status", "title"],
            json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal("準備系列行為基準", json.RootElement.GetProperty("title").GetString());
        Assert.Equal("Standard", json.RootElement.GetProperty("kind").GetString());
        Assert.Equal("High", json.RootElement.GetProperty("priority").GetString());
        Assert.Equal("Open", json.RootElement.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("assignee").ValueKind);
        Assert.Equal(factory.UtcNow, json.RootElement.GetProperty("createdAtUtc").GetDateTimeOffset());
        Assert.Equal(dueAtUtc, json.RootElement.GetProperty("dueAtUtc").GetDateTimeOffset());
    }

    [Fact]
    public async Task Create_WhenKindIsBlank_DefaultsToStandard()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/work-items",
            new
            {
                title = "空白種類沿用標準項目",
                priority = "Normal",
                dueAtUtc = factory.UtcNow.AddDays(1),
                kind = " \t"
            },
            cancellationToken);
        var workItem = await response.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(workItem);
        Assert.Equal("Standard", workItem.Kind);
    }

    [Fact]
    public async Task Complete_ApprovalRequiresAssigneeAndSucceedsAfterAssignment()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var createResponse = await client.PostAsJsonAsync(
            "/api/work-items",
            new
            {
                title = "需要負責人的核准項目",
                priority = "High",
                dueAtUtc = factory.UtcNow.AddDays(1),
                kind = "aPpRoVaL"
            },
            cancellationToken);
        var created = await createResponse.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);
        Assert.Equal("Approval", created.Kind);

        using var rejectedCompleteResponse = await client.PutAsync(
            $"/api/work-items/{created.Id}/complete",
            null,
            cancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, rejectedCompleteResponse.StatusCode);

        using var assignResponse = await client.PutAsJsonAsync(
            $"/api/work-items/{created.Id}/assignee",
            new { assignee = "approver@example.test" },
            cancellationToken);
        var assigned = await assignResponse.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        Assert.NotNull(assigned);
        Assert.Equal("Open", assigned.Status);
        Assert.Equal("Approval", assigned.Kind);

        using var completedResponse = await client.PutAsync(
            $"/api/work-items/{created.Id}/complete",
            null,
            cancellationToken);
        var completed = await completedResponse.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);
        Assert.Equal(HttpStatusCode.OK, completedResponse.StatusCode);
        Assert.NotNull(completed);
        Assert.Equal("Completed", completed.Status);
        Assert.Equal("Approval", completed.Kind);
    }

    [Fact]
    public async Task Complete_StandardWithoutAssignee_PreservesExistingSuccessBehavior()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = await CreateWorkItemAsync(client, factory.UtcNow.AddDays(1), cancellationToken);

        using var response = await client.PutAsync(
            $"/api/work-items/{workItem.Id}/complete",
            null,
            cancellationToken);
        var completed = await response.Content.ReadFromJsonAsync<WorkItemContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(completed);
        Assert.Equal("Standard", completed.Kind);
        Assert.Equal("Completed", completed.Status);
        Assert.Null(completed.Assignee);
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

    [Fact]
    public async Task Create_WhenKindContainsUnsupportedCorrection_ReturnsStableValidationMessage()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/work-items",
            new
            {
                title = "拒絕自動修正種類",
                priority = "Normal",
                dueAtUtc = factory.UtcNow.AddDays(1),
                kind = " Approval "
            },
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "種類只接受 Standard 或 Approval。",
            json.RootElement.GetProperty("errors").GetProperty("Kind")[0].GetString());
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
        string Kind,
        string Priority,
        string Status,
        DateTimeOffset DueAtUtc,
        string? Assignee,
        DateTimeOffset CreatedAtUtc);
}
