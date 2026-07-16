using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentRequestTracker.Api.Data;
using AgentRequestTracker.Api.DTOs;
using Microsoft.Extensions.DependencyInjection;

namespace AgentRequestTracker.Api.Tests;

public class RequestsApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public RequestsApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        ResetDatabase();
    }

    private void ResetDatabase()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.SupportRequests.RemoveRange(db.SupportRequests);
        db.SaveChanges();
    }

    private static CreateSupportRequestDto SampleRequest(string subject = "Cannot log in to Salesforce") => new()
    {
        AgentName = "Jane Agent",
        CountyOffice = "Wake County",
        Subject = subject,
        Description = "Detailed description of the issue the agent is facing.",
        Category = Models.RequestCategory.SalesforceAccess,
        Priority = Models.RequestPriority.High
    };

    [Fact]
    public async Task GetAll_ReturnsEmptyList_WhenNoRequestsExist()
    {
        var response = await _client.GetAsync("/api/requests");

        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<List<SupportRequestResponse>>(JsonOptions);
        Assert.NotNull(results);
        Assert.Empty(results!);
    }

    [Fact]
    public async Task Create_ThenGetById_ReturnsTheCreatedRequest()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/requests", SampleRequest(), JsonOptions);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<SupportRequestResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);
        Assert.Equal(Models.RequestStatus.New, created.Status);

        var getResponse = await _client.GetAsync($"/api/requests/{created.Id}");
        getResponse.EnsureSuccessStatusCode();
        var fetched = await getResponse.Content.ReadFromJsonAsync<SupportRequestResponse>(JsonOptions);
        Assert.Equal(created.Subject, fetched!.Subject);
    }

    [Fact]
    public async Task Create_WithMissingRequiredField_ReturnsBadRequest()
    {
        var invalid = SampleRequest();
        invalid.AgentName = string.Empty;

        var response = await _client.PostAsJsonAsync("/api/requests", invalid, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_FiltersByStatus()
    {
        var created = await CreateAsync(SampleRequest("Filter target"));
        await _client.PatchAsJsonAsync($"/api/requests/{created.Id}/status",
            new UpdateStatusDto { Status = Models.RequestStatus.Resolved }, JsonOptions);
        await CreateAsync(SampleRequest("Should stay new"));

        var response = await _client.GetAsync("/api/requests?status=Resolved");
        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<List<SupportRequestResponse>>(JsonOptions);

        var single = Assert.Single(results!);
        Assert.Equal("Filter target", single.Subject);
        Assert.Equal(Models.RequestStatus.Resolved, single.Status);
    }

    [Fact]
    public async Task UpdateStatus_ChangesStatusAndResolutionNotes()
    {
        var created = await CreateAsync(SampleRequest());

        var response = await _client.PatchAsJsonAsync($"/api/requests/{created.Id}/status",
            new UpdateStatusDto { Status = Models.RequestStatus.Closed, ResolutionNotes = "Resolved via password reset." },
            JsonOptions);

        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<SupportRequestResponse>(JsonOptions);
        Assert.Equal(Models.RequestStatus.Closed, updated!.Status);
        Assert.Equal("Resolved via password reset.", updated.ResolutionNotes);
    }

    [Fact]
    public async Task Delete_RemovesRequest_SoSubsequentGetReturnsNotFound()
    {
        var created = await CreateAsync(SampleRequest());

        var deleteResponse = await _client.DeleteAsync($"/api/requests/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/requests/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Update_ForNonExistentId_ReturnsNotFound()
    {
        var dto = new UpdateSupportRequestDto
        {
            AgentName = "Nobody",
            CountyOffice = "Wake County",
            Subject = "Does not exist",
            Description = "n/a",
            Category = Models.RequestCategory.Other,
            Priority = Models.RequestPriority.Low,
            Status = Models.RequestStatus.New
        };

        var response = await _client.PutAsJsonAsync("/api/requests/999999", dto, JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetStats_ReflectsCreatedRequests()
    {
        await CreateAsync(SampleRequest("Stat check one"));
        var urgent = SampleRequest("Stat check two");
        urgent.Priority = Models.RequestPriority.Urgent;
        await CreateAsync(urgent);

        var response = await _client.GetAsync("/api/requests/stats");
        response.EnsureSuccessStatusCode();
        var stats = await response.Content.ReadFromJsonAsync<StatsResponse>(JsonOptions);

        Assert.Equal(2, stats!.Total);
        Assert.Equal(1, stats.ByPriority["Urgent"]);
        Assert.Equal(2, stats.ByStatus["New"]);
    }

    private async Task<SupportRequestResponse> CreateAsync(CreateSupportRequestDto dto)
    {
        var response = await _client.PostAsJsonAsync("/api/requests", dto, JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SupportRequestResponse>(JsonOptions))!;
    }
}
