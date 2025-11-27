using System.Net;
using System.Net.Http.Json;
using FirebirdAdmin.Domain;
using FirebirdAdmin.Domain.Monitoring;
using FirebirdAdmin.DTOs;
using FirebirdAdmin.Persistence;
using Gridify;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FirebirdAdmin.IntegrationTests;

[TestClass]
public class MonitoringEndpointsTests : IntegrationTestBase
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private FirebirdDatabase _testDatabase = null!;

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

        // Apply migrations and seed test database
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        await dbContext.Database.MigrateAsync(TestContext.CancellationToken);

        // Create a test database for the tests
        _testDatabase = new FirebirdDatabase
        {
            Id = Guid.NewGuid(),
            Name = "Test DB",
            DatabasePath = "/path/to/db.fdb",
            Server = "localhost",
            Port = 3050,
            Username = "SYSDBA",
            EncryptedPassword = "encrypted",
            Charset = "UTF8",
            Role = "RDB$ADMIN",
            Dialect = 3,
            ConnectionTimeout = 15,
            PollingIntervalSeconds = 60
        };
        dbContext.FirebirdDatabases.Add(_testDatabase);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);
    }

    [TestCleanup]
    public override async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await base.DisposeAsync();
    }

    #region TriggerCollection Tests

    [TestMethod]
    public async Task TriggerCollection_ShouldReturn202Accepted_WithoutDatabaseId()
    {
        // Arrange
        var request = new CollectRequestDto(null);

        // Act
        var response = await _client.PostAsJsonAsync("/api/monitoring/collect", request, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
        
        var content = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        Assert.Contains("Collection started", content);
        Assert.Contains("/api/monitoring-runs", content);
    }

    [TestMethod]
    public async Task TriggerCollection_ShouldReturn202Accepted_WithDatabaseId()
    {
        // Arrange
        var request = new CollectRequestDto(_testDatabase.Id);

        // Act
        var response = await _client.PostAsJsonAsync("/api/monitoring/collect", request, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
        
        var content = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        Assert.Contains("Collection started", content);
        Assert.Contains($"/api/databases/{_testDatabase.Id}/monitoring-runs", content);
    }

    [TestMethod]
    public async Task TriggerCollection_ShouldReturn202Accepted_WithNullRequest()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/monitoring/collect", (CollectRequestDto?)null, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
    }

    #endregion

    #region GetMonitoringRunsByDatabase Tests

    [TestMethod]
    public async Task GetMonitoringRunsByDatabase_ShouldReturn404_WhenDatabaseNotFound()
    {
        // Act
        var response = await _client.GetAsync($"/api/databases/{Guid.NewGuid()}/monitoring-runs?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabase_ShouldReturnEmptyPaging_WhenNoRuns()
    {
        // Act
        var response = await _client.GetAsync($"/api/databases/{_testDatabase.Id}/monitoring-runs?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<MonitoringRunDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
        Assert.IsNotNull(result.Data);
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabase_ShouldReturnRuns_WhenRunsExist()
    {
        // Arrange - create monitoring runs
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run1 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-2),
            CompletedAt = DateTimeOffset.UtcNow.AddHours(-1)
        };
        var run2 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-1),
            CompletedAt = DateTimeOffset.UtcNow
        };
        
        dbContext.FBMonitoringRuns.AddRange(run1, run2);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/databases/{_testDatabase.Id}/monitoring-runs?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<MonitoringRunDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(2, result.Data.Count());
        
        // Verify DTOs contain expected data
        var firstRun = result.Data.First();
        Assert.AreEqual(_testDatabase.Id, firstRun.DatabaseId);
        Assert.AreEqual(_testDatabase.Name, firstRun.DatabaseName);
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabase_ShouldIncludeCounts()
    {
        // Arrange - create monitoring run with attachments and transactions
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow,
            CompletedAt = DateTimeOffset.UtcNow.AddMinutes(1)
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        dbContext.FBAttachments.Add(attachment);

        var transaction = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 100,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 100,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        };
        dbContext.FBTransactions.Add(transaction);

        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/databases/{_testDatabase.Id}/monitoring-runs?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<MonitoringRunDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        var runDto = result.Data.First();
        Assert.AreEqual(1, runDto.AttachmentCount);
        Assert.AreEqual(1, runDto.TransactionCount);
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabase_ShouldSupportPagination()
    {
        // Arrange - create 15 monitoring runs
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var runs = Enumerable.Range(0, 15).Select(i => new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-i)
        }).ToList();
        
        dbContext.FBMonitoringRuns.AddRange(runs);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync(
            $"/api/databases/{_testDatabase.Id}/monitoring-runs?page=1&pageSize=10", 
            TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<MonitoringRunDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(15, result.Count);
        Assert.AreEqual(10, result.Data.Count());
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabase_ShouldSupportOrdering()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run1 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-2)
        };
        var run2 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-1)
        };
        
        dbContext.FBMonitoringRuns.AddRange(run1, run2);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync(
            $"/api/databases/{_testDatabase.Id}/monitoring-runs?page=1&pageSize=10&orderBy=StartedAt desc", 
            TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<MonitoringRunDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(run2.Id, result.Data.First().Id); // Most recent first
    }

    #endregion

    #region GetMonitoringRunById Tests

    [TestMethod]
    public async Task GetMonitoringRunById_ShouldReturn404_WhenNotFound()
    {
        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{Guid.NewGuid()}", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task GetMonitoringRunById_ShouldReturnRun_WhenExists()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow,
            CompletedAt = DateTimeOffset.UtcNow.AddMinutes(5)
        };
        dbContext.FBMonitoringRuns.Add(run);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{run.Id}", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<MonitoringRunDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(run.Id, result.Id);
        Assert.AreEqual(_testDatabase.Id, result.DatabaseId);
        Assert.AreEqual(_testDatabase.Name, result.DatabaseName);
    }

    [TestMethod]
    public async Task GetMonitoringRunById_ShouldIncludeCounts()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        // Add 3 attachments
        var attachments = Enumerable.Range(1, 3).Select(i => new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = i,
            User = $"USER_{i}"
        }).ToList();
        dbContext.FBAttachments.AddRange(attachments);

        // Add 2 transactions
        var transactions = Enumerable.Range(1, 2).Select(i => new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 100 + i,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 100,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        }).ToList();
        dbContext.FBTransactions.AddRange(transactions);

        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{run.Id}", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<MonitoringRunDetailDto>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(3, result.AttachmentCount);
        Assert.AreEqual(2, result.TransactionCount);
    }

    #endregion

    #region GetAttachmentsByMonitoringRun Tests

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRun_ShouldReturn404_WhenRunNotFound()
    {
        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{Guid.NewGuid()}/attachments?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRun_ShouldReturnEmptyPaging_WhenNoAttachments()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{run.Id}/attachments?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<AttachmentDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRun_ShouldReturnAttachments_WhenExist()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment1 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA",
            RemoteAddress = "192.168.1.1",
            State = 1
        };
        var attachment2 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 2,
            User = "APP_USER",
            RemoteAddress = "192.168.1.2",
            State = 1
        };

        dbContext.FBAttachments.AddRange(attachment1, attachment2);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{run.Id}/attachments?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<AttachmentDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(2, result.Data.Count());
        
        var firstAttachment = result.Data.First();
        Assert.IsNotNull(firstAttachment.User);
        Assert.IsNotNull(firstAttachment.RemoteAddress);
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRun_ShouldSupportGridifyFiltering()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment1 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA",
            State = 1
        };
        var attachment2 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 2,
            User = "APP_USER",
            State = 1
        };

        dbContext.FBAttachments.AddRange(attachment1, attachment2);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync(
            $"/api/monitoring-runs/{run.Id}/attachments?page=1&pageSize=10&filter=User=SYSDBA", 
            TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<AttachmentDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("SYSDBA", result.Data.First().User);
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRun_ShouldSupportPagination()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachments = Enumerable.Range(1, 15).Select(i => new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = i,
            User = $"USER_{i}"
        }).ToList();

        dbContext.FBAttachments.AddRange(attachments);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync(
            $"/api/monitoring-runs/{run.Id}/attachments?page=1&pageSize=10", 
            TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<AttachmentDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(15, result.Count);
        Assert.AreEqual(10, result.Data.Count());
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRun_ShouldIncludeTransactionCount()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        dbContext.FBAttachments.Add(attachment);

        var transactions = Enumerable.Range(1, 3).Select(i => new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 100 + i,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 100,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        }).ToList();
        dbContext.FBTransactions.AddRange(transactions);

        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{run.Id}/attachments?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<AttachmentDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        var attachmentDto = result.Data.First();
        Assert.AreEqual(3, attachmentDto.TransactionCount);
    }

    #endregion

    #region GetTransactionsByMonitoringRun Tests

    [TestMethod]
    public async Task GetTransactionsByMonitoringRun_ShouldReturn404_WhenRunNotFound()
    {
        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{Guid.NewGuid()}/transactions?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRun_ShouldReturnEmptyPaging_WhenNoTransactions()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{run.Id}/transactions?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<TransactionDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRun_ShouldReturnTransactions_WhenExist()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        dbContext.FBAttachments.Add(attachment);

        var transaction1 = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 100,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 100,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        };
        var transaction2 = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 101,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 101,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        };

        dbContext.FBTransactions.AddRange(transaction1, transaction2);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync($"/api/monitoring-runs/{run.Id}/transactions?page=1&pageSize=10", TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<TransactionDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(2, result.Data.Count());
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRun_ShouldSupportGridifyFiltering()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        dbContext.FBAttachments.Add(attachment);

        var transaction1 = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 100,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 100,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        };
        var transaction2 = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 101,
            AttachmentId = 1,
            State = 2,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 101,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        };

        dbContext.FBTransactions.AddRange(transaction1, transaction2);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync(
            $"/api/monitoring-runs/{run.Id}/transactions?page=1&pageSize=10&filter=State=1", 
            TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<TransactionDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(100, result.Data.First().TransactionId);
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRun_ShouldSupportPagination()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        dbContext.FBAttachments.Add(attachment);

        var transactions = Enumerable.Range(1, 15).Select(i => new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 100 + i,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 100 + i,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        }).ToList();

        dbContext.FBTransactions.AddRange(transactions);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync(
            $"/api/monitoring-runs/{run.Id}/transactions?page=1&pageSize=10", 
            TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<TransactionDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(15, result.Count);
        Assert.AreEqual(10, result.Data.Count());
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRun_ShouldSupportOrdering()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
        
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        dbContext.FBAttachments.Add(attachment);

        var transaction1 = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 100,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow.AddMinutes(-10),
            TopTransaction = 100,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        };
        var transaction2 = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            TransactionId = 101,
            AttachmentId = 1,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 101,
            OldestTransaction = 50,
            OldestActive = 75,
            IsolationMode = 1,
            LockTimeout = 30,
            ReadOnly = 0,
            AutoCommit = 0,
            AutoUndo = 1,
            StatId = 1
        };

        dbContext.FBTransactions.AddRange(transaction1, transaction2);
        await dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var response = await _client.GetAsync(
            $"/api/monitoring-runs/{run.Id}/transactions?page=1&pageSize=10&orderBy=TransactionId desc", 
            TestContext.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Paging<TransactionDto>>(TestContext.CancellationToken);
        Assert.IsNotNull(result);
        Assert.AreEqual(101, result.Data.First().TransactionId); // Highest transaction ID first
    }

    #endregion

    public TestContext TestContext { get; set; }
}
