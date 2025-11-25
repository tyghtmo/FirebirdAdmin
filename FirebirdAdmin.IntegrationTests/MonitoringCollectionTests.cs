using FirebirdAdmin.Domain;
using FirebirdAdmin.Persistence;
using FirebirdAdmin.Services.Collector;
using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Services.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using FirebirdSql.Data.FirebirdClient;
using FirebirdAdmin.Domain.Monitoring;

namespace FirebirdAdmin.IntegrationTests;

[TestClass]
public class MonitoringCollectionTests : IntegrationTestBase
{
    private FirebirdAdminDbContext _dbContext = null!;
    private FirebirdConnectionFactory _connectionFactory = null!;
    private CredentialManager _credentialManager = null!;

    [TestInitialize]
    public override async Task InitializeAsync()
    {
        // Initialize containers
        await base.InitializeAsync();

        // Setup DbContext
        var options = new DbContextOptionsBuilder<FirebirdAdminDbContext>()
            .UseNpgsql(GetPostgresConnectionString())
            .Options;

        _dbContext = new FirebirdAdminDbContext(options);
        await _dbContext.Database.EnsureCreatedAsync(TestContext.CancellationToken);

        // Setup Configuration and CredentialManager
        var inMemorySettings = new Dictionary<string, string?> {
            {"Encryption:Key", "M0r3S3cr3tK3y123456789012345678901234567890="}
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        _credentialManager = new CredentialManager(configuration);
        _connectionFactory = new FirebirdConnectionFactory(_credentialManager);
    }

    [TestCleanup]
    public override async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            await _dbContext.DisposeAsync();
        }
        await base.DisposeAsync();
    }

    [TestMethod]
    public async Task CollectAttachments_ShouldReturnData()
    {
        // Arrange
        var firebirdDb = await SetupFirebirdDatabase();
        var monitoringRun = await SetupMonitoringRun(firebirdDb.Id);
        var collector = new FBAttachmentsCollector(_connectionFactory, _dbContext, NullLogger<FBAttachmentsCollector>.Instance);

        // Act
        var result = await collector.CollectAsync(monitoringRun, CancellationToken.None);

        // Assert
        Assert.IsNotNull(result);
        // We expect at least one attachment (the collector itself)
        Assert.AreNotEqual(0, result.Count, "Should have collected at least one attachment");
    }

    [TestMethod]
    public async Task CollectTransactions_ShouldReturnData()
    {
        // Arrange
        var firebirdDb = await SetupFirebirdDatabase();
        var monitoringRun = await SetupMonitoringRun(firebirdDb.Id);
        
        // Open a connection and start a transaction to ensure there is something to collect
        using var connection = new FbConnection(GetFirebirdConnectionString());
        connection.Open();
        using var transaction = connection.BeginTransaction();

        // We need to collect attachments first because of FK constraint
        var attachmentCollector = new FBAttachmentsCollector(_connectionFactory, _dbContext, NullLogger<FBAttachmentsCollector>.Instance);
        await attachmentCollector.CollectAsync(monitoringRun, CancellationToken.None);

        var collector = new FBTransactionsCollector(_connectionFactory, _dbContext, NullLogger<FBTransactionsCollector>.Instance);

        // Act
        var result = await collector.CollectAsync(monitoringRun, CancellationToken.None);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreNotEqual(0, result.Count, "Should have collected at least one transaction");
    }

    [TestMethod]
    public async Task Collect_ShouldThrow_WhenConnectionFails()
    {
        // Arrange
        var encryptedPassword = _credentialManager.Encrypt(FIREBIRD_ROOT_PASSWORD);
        var firebirdDb = new FirebirdDatabase
        {
            Name = "Invalid DB",
            DatabasePath = FIREBIRD_DATABASE_PATH,
            Server = "invalid-host",
            Port = 12345,
            Username = "SYSDBA",
            EncryptedPassword = encryptedPassword,
            Charset = FIREBIRD_DEFAULT_CHARSET,
            Role = "",
            Dialect = 3,
            ConnectionTimeout = 1,
            PollingIntervalSeconds = 60
        };

        _dbContext.FirebirdDatabases.Add(firebirdDb);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var monitoringRun = await SetupMonitoringRun(firebirdDb.Id);

        var collector = new FBAttachmentsCollector(_connectionFactory, _dbContext, NullLogger<FBAttachmentsCollector>.Instance);

        // Act & Assert
        try
        {
            await collector.CollectAsync(monitoringRun, CancellationToken.None);
            Assert.Fail("Expected exception was not thrown.");
        }
        catch (Exception ex) when (ex is not AssertFailedException)
        {
            // Expected
        }
    }

    private async Task<FirebirdDatabase> SetupFirebirdDatabase()
    {
        // Create the Firebird database
        FbConnection.CreateDatabase(GetFirebirdConnectionString(), 4096, true, true);

        var encryptedPassword = _credentialManager.Encrypt(FIREBIRD_ROOT_PASSWORD);
        var firebirdDb = new FirebirdDatabase
        {
            Name = "Test DB",
            DatabasePath = FIREBIRD_DATABASE_PATH,
            Server = _firebirdContainer.Hostname,
            Port = _firebirdContainer.GetMappedPublicPort(FIREBIRD_PORT),
            Username = "SYSDBA",
            EncryptedPassword = encryptedPassword,
            Charset = FIREBIRD_DEFAULT_CHARSET,
            Role = "",
            Dialect = 3,
            ConnectionTimeout = 15,
            PollingIntervalSeconds = 60
        };

        _dbContext.FirebirdDatabases.Add(firebirdDb);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        return firebirdDb;
    }

    private async Task<FBMonitoringRun> SetupMonitoringRun(Guid databaseId)
    {
        var monitoringRun = new FBMonitoringRun
        {
            DatabaseId = databaseId,
            StartedAt = DateTimeOffset.UtcNow
        };

        _dbContext.FBMonitoringRuns.Add(monitoringRun);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        return monitoringRun;
    }

    public TestContext TestContext { get; set; }
}
