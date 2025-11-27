using System.Net.Http.Json;
using FirebirdAdmin.DTOs;
using FirebirdAdmin.Persistence;
using Gridify;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FirebirdAdmin.IntegrationTests;

[TestClass]
public class DatabaseEndpointsTests : IntegrationTestBase
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [TestInitialize]
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        {"Encryption:Key", "MDEyMzQ1Njc4OTAxMjM0NTY3ODkwMTIzNDU2Nzg5MDE="}
                    });
                });

                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<FirebirdAdminDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<FirebirdAdminDbContext>(options =>
                    {
                        options.UseNpgsql(_postgresContainer.GetConnectionString());
                    });
                });
            });

        _client = _factory.CreateClient();

        // Apply migrations
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        await dbContext.Database.MigrateAsync(TestContext.CancellationToken);
    }

    [TestCleanup]
    public override async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await base.DisposeAsync();
    }

    [TestMethod]
    public async Task GetAllDatabases_ShouldReturnEmptyList_WhenNoDatabasesExist()
    {
        var response = await _client.GetAsync("/api/databases?page=1&pageSize=10", TestContext.CancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<Paging<DatabaseSummaryDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task CreateDatabase_ShouldCreateDatabase()
    {
        var createDto = new CreateDatabaseDto(
            "Test DB",
            "/path/to/db.fdb",
            "localhost",
            3050,
            "SYSDBA",
            "masterkey",
            "UTF8",
            "RDB$ADMIN",
            3,
            15,
            60
        );

        var response = await _client.PostAsJsonAsync("/api/databases", createDto, cancellationToken: TestContext.CancellationToken);
        response.EnsureSuccessStatusCode();

        var createdDb = await response.Content.ReadFromJsonAsync<DatabaseDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(createdDb);
        Assert.AreEqual(createDto.Name, createdDb.Name);
        Assert.AreNotEqual(Guid.Empty, createdDb.Id);

        // Verify it exists in the list
        var listResponse = await _client.GetAsync("/api/databases?page=1&pageSize=10", TestContext.CancellationToken);
        var result = await listResponse.Content.ReadFromJsonAsync<Paging<DatabaseSummaryDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
    }

    [TestMethod]
    public async Task GetDatabaseById_ShouldReturnDatabase()
    {
        // Create first
        var createDto = new CreateDatabaseDto(
            "Test DB",
            "/path/to/db.fdb",
            "localhost",
            3050,
            "SYSDBA",
            "masterkey",
            "UTF8",
            "RDB$ADMIN",
            3,
            15,
            60
        );
        var createResponse = await _client.PostAsJsonAsync("/api/databases", createDto, cancellationToken: TestContext.CancellationToken);
        var createdDb = await createResponse.Content.ReadFromJsonAsync<DatabaseDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(createdDb);

        // Get by ID
        var response = await _client.GetAsync($"/api/databases/{createdDb.Id}", TestContext.CancellationToken);
        response.EnsureSuccessStatusCode();

        var db = await response.Content.ReadFromJsonAsync<DatabaseDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(db);
        Assert.AreEqual(createdDb.Id, db.Id);
        Assert.AreEqual("Test DB", db.Name);
    }

    [TestMethod]
    public async Task UpdateDatabase_ShouldUpdateDatabase()
    {
        // Create first
        var createDto = new CreateDatabaseDto(
            "Test DB",
            "/path/to/db.fdb",
            "localhost",
            3050,
            "SYSDBA",
            "masterkey",
            "UTF8",
            "RDB$ADMIN",
            3,
            15,
            60
        );
        var createResponse = await _client.PostAsJsonAsync("/api/databases", createDto, cancellationToken: TestContext.CancellationToken);
        var createdDb = await createResponse.Content.ReadFromJsonAsync<DatabaseDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(createdDb);

        // Update
        var updateDto = new UpdateDatabaseDto(
            "Updated DB",
            "/path/to/updated.fdb",
            "remotehost",
            3051,
            "NEWUSER",
            "newpassword",
            "WIN1252",
            "NONE",
            1,
            30,
            120
        );

        var response = await _client.PutAsJsonAsync($"/api/databases/{createdDb.Id}", updateDto, cancellationToken: TestContext.CancellationToken);
        response.EnsureSuccessStatusCode();

        var updatedDb = await response.Content.ReadFromJsonAsync<DatabaseDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(updatedDb);
        Assert.AreEqual("Updated DB", updatedDb.Name);
        Assert.AreEqual("remotehost", updatedDb.Server);
    }

    [TestMethod]
    public async Task DeleteDatabase_ShouldDeleteDatabase()
    {
        // Create first
        var createDto = new CreateDatabaseDto(
            "Test DB",
            "/path/to/db.fdb",
            "localhost",
            3050,
            "SYSDBA",
            "masterkey",
            "UTF8",
            "RDB$ADMIN",
            3,
            15,
            60
        );
        var createResponse = await _client.PostAsJsonAsync("/api/databases", createDto, cancellationToken: TestContext.CancellationToken);
        var createdDb = await createResponse.Content.ReadFromJsonAsync<DatabaseDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(createdDb);

        // Delete
        var response = await _client.DeleteAsync($"/api/databases/{createdDb.Id}", TestContext.CancellationToken);
        response.EnsureSuccessStatusCode();

        // Verify it's gone
        var getResponse = await _client.GetAsync($"/api/databases/{createdDb.Id}", TestContext.CancellationToken);
        Assert.AreEqual(System.Net.HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    public TestContext TestContext { get; set; }
}
