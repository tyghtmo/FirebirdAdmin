using FirebirdAdmin.Domain;
using FirebirdAdmin.Persistence;
using FirebirdAdmin.Services.Collector;
using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Services.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using FirebirdSql.Data.FirebirdClient;
using FirebirdAdmin.Domain.Monitoring;

namespace FirebirdAdmin.IntegrationTests;

[TestClass]
public class MonitoringCollectorTests : IntegrationTestBase
{
    private FirebirdAdminDbContext _dbContext = null!;
    private FirebirdConnectionFactory _connectionFactory = null!;
    private CredentialManager _credentialManager = null!;
    private List<ICollector> _collectors = new();
    private MonitoringCollector _monitoringCollector = null!;

    public TestContext TestContext { get; set; }

    [TestInitialize]
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        var options = new DbContextOptionsBuilder<FirebirdAdminDbContext>()
            .UseNpgsql(GetPostgresConnectionString())
            .Options;

        _dbContext = new FirebirdAdminDbContext(options);
        await _dbContext.Database.EnsureCreatedAsync(TestContext.CancellationToken);

        var inMemorySettings = new Dictionary<string, string?> {
            {"Encryption:Key", "M0r3S3cr3tK3y123456789012345678901234567890="}
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        _credentialManager = new CredentialManager(configuration);
        _connectionFactory = new FirebirdConnectionFactory(_credentialManager);

        // Use real collectors
        _collectors.Add(new FBAttachmentsCollector(_connectionFactory, _dbContext, NullLogger<FBAttachmentsCollector>.Instance));
        _collectors.Add(new FBTransactionsCollector(_connectionFactory, _dbContext, NullLogger<FBTransactionsCollector>.Instance));

        _monitoringCollector = new MonitoringCollector(_collectors, _dbContext, NullLogger<MonitoringCollector>.Instance);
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
    public async Task CollectAllAsync_ShouldCreateRunsAndCollectData_ForMultipleDatabases()
    {
        // Arrange
        var db1 = await SetupFirebirdDatabase("db1.fdb");
        var db2 = await SetupFirebirdDatabase("db2.fdb");

        // Act
        await _monitoringCollector.CollectAllAsync(CancellationToken.None);

        // Assert
        var runs = await _dbContext.FBMonitoringRuns.ToListAsync(TestContext.CancellationToken);
        Assert.HasCount(2, runs, "Should have created 2 monitoring runs");

        var run1 = runs.FirstOrDefault(r => r.DatabaseId == db1.Id);
        var run2 = runs.FirstOrDefault(r => r.DatabaseId == db2.Id);

        Assert.IsNotNull(run1, "Run for DB1 not found");
        Assert.IsNotNull(run2, "Run for DB2 not found");

        Assert.IsNotNull(run1.CompletedAt, "Run 1 should be completed");
        Assert.IsNotNull(run2.CompletedAt, "Run 2 should be completed");

        var attachments = await _dbContext.FBAttachments.ToListAsync(TestContext.CancellationToken);
        Assert.IsTrue(attachments.Any(a => a.MonitoringRunId == run1.Id), "Should have attachments for run 1");
        Assert.IsTrue(attachments.Any(a => a.MonitoringRunId == run2.Id), "Should have attachments for run 2");

        var transactions = await _dbContext.FBTransactions.ToListAsync(TestContext.CancellationToken);
        Assert.IsTrue(transactions.Any(t => t.MonitoringRunId == run1.Id), "Should have transactions for run 1");
        Assert.IsTrue(transactions.Any(t => t.MonitoringRunId == run2.Id), "Should have transactions for run 2");
    }

    [TestMethod]
    public async Task CollectAllAsync_ShouldContinue_WhenOneCollectorFails()
    {
        // Arrange
        var db = await SetupFirebirdDatabase("test.fdb");
        
        var failingCollector = new FailingCollector();

        var collectors = new List<ICollector> 
        { 
            failingCollector,
            new FBAttachmentsCollector(_connectionFactory, _dbContext, NullLogger<FBAttachmentsCollector>.Instance)
        };

        var monitoringCollector = new MonitoringCollector(collectors, _dbContext, NullLogger<MonitoringCollector>.Instance);

        // Act
        await monitoringCollector.CollectAllAsync(CancellationToken.None);

        // Assert
        var runs = await _dbContext.FBMonitoringRuns.ToListAsync(TestContext.CancellationToken);
        Assert.HasCount(1, runs);
        Assert.IsNotNull(runs[0].CompletedAt);
        
        // Verify attachments were still collected despite the other collector failing
        var attachments = await _dbContext.FBAttachments.ToListAsync(TestContext.CancellationToken);
        Assert.IsNotEmpty(attachments, "Attachments should still be collected");
    }

    private class FailingCollector : ICollector
    {
        public Task CollectAsync(FBMonitoringRun monitoringRun, CancellationToken cancellationToken)
        {
            throw new Exception("Collector failed");
        }
    }

    [TestMethod]
    public async Task CollectAllAsync_ShouldContinue_WhenOneDatabaseFails()
    {
        // Arrange
        var db1 = await SetupFirebirdDatabase("db1.fdb");
        
        // Setup invalid DB
        var encryptedPassword = _credentialManager.Encrypt(FIREBIRD_ROOT_PASSWORD);
        var db2 = new FirebirdDatabase
        {
            Name = "Invalid DB",
            DatabasePath = "/var/lib/firebird/data/invalid.fdb",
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
        _dbContext.FirebirdDatabases.Add(db2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        await _monitoringCollector.CollectAllAsync(CancellationToken.None);

        // Assert
        var runs = await _dbContext.FBMonitoringRuns.ToListAsync(TestContext.CancellationToken);
        Assert.HasCount(2, runs, "Should have created runs for both databases");

        var run1 = runs.FirstOrDefault(r => r.DatabaseId == db1.Id);
        var run2 = runs.FirstOrDefault(r => r.DatabaseId == db2.Id);

        Assert.IsNotNull(run1, "Run for DB1 not found");
        Assert.IsNotNull(run2, "Run for DB2 not found");

        Assert.IsNotNull(run1.CompletedAt);
        Assert.IsNotNull(run2.CompletedAt);

        // DB1 should have data
        var attachments1 = await _dbContext.FBAttachments.Where(a => a.MonitoringRunId == run1.Id).ToListAsync(TestContext.CancellationToken);
        Assert.IsNotEmpty(attachments1, "DB1 should have attachments");

        // DB2 should NOT have data
        var attachments2 = await _dbContext.FBAttachments.Where(a => a.MonitoringRunId == run2.Id).ToListAsync(TestContext.CancellationToken);
        Assert.IsEmpty(attachments2, "DB2 should not have attachments");
    }

    private async Task<FirebirdDatabase> SetupFirebirdDatabase(string dbFilename)
    {
        var connectionString = GetFirebirdConnectionString(dbFilename);
        // Create the Firebird database
        FbConnection.CreateDatabase(connectionString, 4096, true, true);

        var encryptedPassword = _credentialManager.Encrypt(FIREBIRD_ROOT_PASSWORD);
        var firebirdDb = new FirebirdDatabase
        {
            Name = dbFilename,
            DatabasePath = $"/var/lib/firebird/data/{dbFilename}",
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

    private string GetFirebirdConnectionString(string dbFilename)
    {
        var host = _firebirdContainer.Hostname;
        var port = _firebirdContainer.GetMappedPublicPort(3050);
        var path = $"/var/lib/firebird/data/{dbFilename}";
        return $"User=SYSDBA;Password=masterkey;Database={host}/{port}:{path};DataSource={host};Port={port};Dialect=3;Charset=NONE;Role=;Connection lifetime=15;Pooling=true;MinPoolSize=0;MaxPoolSize=50;Packet Size=8192;ServerType=0;";
    }
}
