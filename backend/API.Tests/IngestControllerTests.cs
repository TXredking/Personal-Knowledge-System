using System.Net;
using System.Net.Http.Json;
using API.Data;
using API.DTOs;
using API.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace API.Tests;

public class IngestControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public IngestControllerTests(WebApplicationFactory<Program> factory)
    {
        // These tests exercise the real API pipeline while swapping external dependencies.
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                // Remove all registrations that contribute to AppDbContext options.
                // EF Core 8+ registers an IDbContextOptionsConfiguration<T> per provider
                // in addition to DbContextOptions<T>; both must be removed to avoid a
                // "multiple providers" error when we re-add with InMemory.
                var toRemove = services
                    .Where(d =>
                        d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                        d.ServiceType == typeof(DbContextOptions) ||
                        (d.ServiceType.IsGenericType &&
                         d.ServiceType.GetGenericTypeDefinition().Name
                             .StartsWith("IDbContextOptionsConfiguration") &&
                         d.ServiceType.GenericTypeArguments.Contains(typeof(AppDbContext))))
                    .ToList();

                foreach (var d in toRemove)
                    services.Remove(d);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()));

                // Replace URL fetching with a fake so tests are fast and deterministic.
                services.Replace(ServiceDescriptor.Scoped<IngestionService>(_ =>
                    new FakeIngestionService()));
            });
        });
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    // --- Validation: type field ---

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenTypeIsMissing()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new { type = "" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenTypeIsUnknown()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new { type = "pdf" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Validation: url type ---

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenTypeIsUrl_AndUrlIsMissing()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new { type = "url" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenTypeIsUrl_AndUrlIsNotAbsolute()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new { type = "url", url = "not-a-url" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Validation: text type ---

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenTypeIsText_AndTextIsMissing()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new { type = "text" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenTypeIsText_AndTextIsWhitespaceOnly()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new { type = "text", text = "   " });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Happy path: text ---

    [Fact]
    public async Task Post_ReturnsOk_WithDocumentId_WhenTextIsValid()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new { type = "text", text = "Some useful content." });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<IngestResponse>();
        Assert.NotNull(body);
        Assert.Equal("ingested", body.Status);
        Assert.True(body.DocumentId > 0);
    }

    // --- Happy path: url ---

    [Fact]
    public async Task Post_ReturnsOk_WithDocumentId_WhenUrlIsValid()
    {
        var response = await CreateClient().PostAsJsonAsync("/ingest", new
        {
            type = "url",
            url = "https://example.com/article"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<IngestResponse>();
        Assert.NotNull(body);
        Assert.Equal("ingested", body.Status);
        Assert.True(body.DocumentId > 0);
    }
}

/// <summary>
/// Stands in for IngestionService so tests verify API behavior without real HTTP calls.
/// </summary>
file class FakeIngestionService : IngestionService
{
    public FakeIngestionService() : base(null!) { }

    public override Task<(string text, string? title)> FetchUrlAsync(string url) =>
        Task.FromResult(("Fetched content from " + url, (string?)"Fake Title"));

    public override string NormalizeText(string text) => text.Trim();
}
