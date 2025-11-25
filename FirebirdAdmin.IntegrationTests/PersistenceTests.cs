using FirebirdAdmin.Domain;
using FirebirdAdmin.Domain.Monitoring;
using FirebirdAdmin.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.IntegrationTests;

[TestClass]
public class PersistenceTests : IntegrationTestBase
{
    private FirebirdAdminDbContext _dbContext = null!;

    [TestInitialize]
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        var options = new DbContextOptionsBuilder<FirebirdAdminDbContext>()
            .UseNpgsql(GetPostgresConnectionString())
            .Options;

        _dbContext = new FirebirdAdminDbContext(options);
        await _dbContext.Database.MigrateAsync(TestContext.CancellationToken);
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
    public async Task Can_CRUD_FirebirdDatabase()
    {
        // Create
        var database = new FirebirdDatabase
        {
            Name = "CRUD Test DB",
            DatabasePath = "/path/to/crud.fdb",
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

        _dbContext.FirebirdDatabases.Add(database);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        Assert.AreNotEqual(Guid.Empty, database.Id);

        // Read
        var retrieved = await _dbContext.FirebirdDatabases.FindAsync(new object[] { database.Id }, cancellationToken: TestContext.CancellationToken);
        Assert.IsNotNull(retrieved);
        Assert.AreEqual("CRUD Test DB", retrieved.Name);

        // Update
        retrieved.Name = "Updated DB Name";
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var updated = await _dbContext.FirebirdDatabases
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == database.Id, TestContext.CancellationToken);
        Assert.IsNotNull(updated);
        Assert.AreEqual("Updated DB Name", updated.Name);

        // Delete
        _dbContext.FirebirdDatabases.Remove(retrieved);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var deleted = await _dbContext.FirebirdDatabases.FindAsync(new object[] { database.Id }, cancellationToken: TestContext.CancellationToken);
        Assert.IsNull(deleted);
    }

    [TestMethod]
    public async Task Can_Add_And_Retrieve_FBAttachments()
    {
        // Arrange
        var database = await CreateTestDatabaseAsync();
        var monitoringRun = await CreateTestMonitoringRunAsync(database.Id);
        var attachment = new FBAttachments
        {
            DatabaseId = database.Id,
            MonitoringRunId = monitoringRun.Id,
            AttachmentId = 12345,
            ServerPid = 1001,
            State = 1,
            AttachmentName = "Test Attachment",
            User = "SYSDBA",
            Role = "RDB$ADMIN",
            RemoteProtocol = "TCP",
            RemoteAddress = "192.168.1.1",
            RemotePid = 2002,
            CharacterSetId = 1,
            Timestamp = DateTimeOffset.UtcNow,
            GarbageCollection = 0,
            RemoteProcess = "MyApp.exe",
            StatId = 1,
            ClientVersion = "5.0.0",
            RemoteVersion = "5.0.0",
            RemoteHost = "ClientHost",
            RemoteOsUser = "ClientUser",
            AuthMethod = "Srp",
            SystemFlag = 0
        };

        // Act
        _dbContext.FBAttachments.Add(attachment);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Assert
        var savedAttachment = await _dbContext.FBAttachments
            .Include(a => a.Database)
            .FirstOrDefaultAsync(a => a.Id == attachment.Id, TestContext.CancellationToken);

        Assert.IsNotNull(savedAttachment);
        Assert.AreEqual(attachment.AttachmentName, savedAttachment.AttachmentName);
        Assert.AreEqual(database.Id, savedAttachment.DatabaseId);
        Assert.IsNotNull(savedAttachment.Database);
        Assert.AreEqual(database.Name, savedAttachment.Database.Name);
    }

    [TestMethod]
    public async Task Can_Add_And_Retrieve_FBTransactions()
    {
        // Arrange
        var database = await CreateTestDatabaseAsync();
        var monitoringRun = await CreateTestMonitoringRunAsync(database.Id);
        var recordedAt = DateTimeOffset.UtcNow;
        var attachmentId = 12345L;

        var attachment = new FBAttachments
        {
            DatabaseId = database.Id,
            MonitoringRunId = monitoringRun.Id,
            AttachmentId = attachmentId,
            State = 1,
            AttachmentName = "Test Attachment",
            User = "SYSDBA",
            Role = "RDB$ADMIN",
            RemoteProtocol = "TCP",
            RemoteAddress = "127.0.0.1",
            RemotePid = 1234,
            CharacterSetId = 0,
            Timestamp = DateTimeOffset.UtcNow,
            GarbageCollection = 0,
            RemoteProcess = "process.exe",
            StatId = 1,
            ClientVersion = "3.0",
            RemoteVersion = "3.0",
            RemoteHost = "localhost",
            RemoteOsUser = "admin",
            AuthMethod = "Srp",
            SystemFlag = 0
        };
        _dbContext.FBAttachments.Add(attachment);

        var transaction = new FBTransactions
        {
            DatabaseId = database.Id,
            MonitoringRunId = monitoringRun.Id,
            TransactionId = 98765,
            AttachmentId = attachmentId,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 98760,
            OldestTransaction = 98000,
            OldestActive = 98700,
            IsolationMode = 1,
            LockTimeout = 0,
            ReadOnly = 0,
            AutoCommit = 1,
            AutoUndo = 1,
            StatId = 5
        };

        // Act
        _dbContext.FBTransactions.Add(transaction);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Assert
        var savedTransaction = await _dbContext.FBTransactions
            .Include(t => t.Database)
            .FirstOrDefaultAsync(t => t.Id == transaction.Id, TestContext.CancellationToken);

        Assert.IsNotNull(savedTransaction);
        Assert.AreEqual(transaction.TransactionId, savedTransaction.TransactionId);
        Assert.AreEqual(database.Id, savedTransaction.DatabaseId);
        Assert.IsNotNull(savedTransaction.Database);
        Assert.AreEqual(database.Name, savedTransaction.Database.Name);
    }

    [TestMethod]
    public async Task Deleting_Database_Cascades_To_Monitoring_Data()
    {
        // Arrange
        var database = await CreateTestDatabaseAsync();
        var monitoringRun = await CreateTestMonitoringRunAsync(database.Id);

        var attachment = new FBAttachments
        {
            DatabaseId = database.Id,
            MonitoringRunId = monitoringRun.Id,
            AttachmentId = 12345,
            ServerPid = 1001,
            State = 1,
            AttachmentName = "Test Attachment",
            User = "SYSDBA",
            Role = "RDB$ADMIN",
            RemoteProtocol = "TCP",
            RemoteAddress = "192.168.1.1",
            RemotePid = 2002,
            CharacterSetId = 1,
            Timestamp = DateTimeOffset.UtcNow,
            GarbageCollection = 0,
            RemoteProcess = "MyApp.exe",
            StatId = 1,
            ClientVersion = "5.0.0",
            RemoteVersion = "5.0.0",
            RemoteHost = "ClientHost",
            RemoteOsUser = "ClientUser",
            AuthMethod = "Srp",
            SystemFlag = 0
        };
        _dbContext.FBAttachments.Add(attachment);

        var transaction = new FBTransactions
        {
            DatabaseId = database.Id,
            MonitoringRunId = monitoringRun.Id,
            TransactionId = 98765,
            AttachmentId = 12345,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 98760,
            OldestTransaction = 98000,
            OldestActive = 98700,
            IsolationMode = 1,
            LockTimeout = 0,
            ReadOnly = 0,
            AutoCommit = 1,
            AutoUndo = 1,
            StatId = 5
        };
        _dbContext.FBTransactions.Add(transaction);

        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        _dbContext.FirebirdDatabases.Remove(database);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Assert
        var deletedAttachment = await _dbContext.FBAttachments.FindAsync(new object[] { attachment.Id }, cancellationToken: TestContext.CancellationToken);
        var deletedTransaction = await _dbContext.FBTransactions.FindAsync(new object[] { transaction.Id }, cancellationToken: TestContext.CancellationToken);

        Assert.IsNull(deletedAttachment, "Attachment should be deleted via cascade");
        Assert.IsNull(deletedTransaction, "Transaction should be deleted via cascade");
    }

    [TestMethod]
    public async Task Can_Save_And_Retrieve_Attachment_With_Transactions()
    {
        // Arrange
        var database = await CreateTestDatabaseAsync();
        var monitoringRun = await CreateTestMonitoringRunAsync(database.Id);
        var attachmentId = 1001L;

        var attachment = new FBAttachments
        {
            DatabaseId = database.Id,
            MonitoringRunId = monitoringRun.Id,
            AttachmentId = attachmentId,
            State = 1,
            AttachmentName = "Test Attachment",
            User = "SYSDBA",
            Role = "RDB$ADMIN",
            RemoteProtocol = "TCP",
            RemoteAddress = "127.0.0.1",
            RemotePid = 1234,
            CharacterSetId = 0,
            Timestamp = DateTimeOffset.UtcNow,
            GarbageCollection = 0,
            RemoteProcess = "process.exe",
            StatId = 1,
            ClientVersion = "3.0",
            RemoteVersion = "3.0",
            RemoteHost = "localhost",
            RemoteOsUser = "admin",
            AuthMethod = "Srp",
            SystemFlag = 0
        };

        var transaction = new FBTransactions
        {
            DatabaseId = database.Id,
            MonitoringRunId = monitoringRun.Id,
            TransactionId = 2001L,
            AttachmentId = attachmentId,
            State = 1,
            Timestamp = DateTimeOffset.UtcNow,
            TopTransaction = 2000,
            OldestTransaction = 1900,
            OldestActive = 1950,
            IsolationMode = 1,
            LockTimeout = 0,
            ReadOnly = 0,
            AutoCommit = 1,
            AutoUndo = 1,
            StatId = 2
        };

        // Establish relationship
        attachment.Transactions.Add(transaction);
        
        _dbContext.FBAttachments.Add(attachment);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        _dbContext.ChangeTracker.Clear();

        // Act
        var savedAttachment = await _dbContext.FBAttachments
            .Include(a => a.Transactions)
            .FirstOrDefaultAsync(a => a.Id == attachment.Id, TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(savedAttachment);
        Assert.HasCount(1, savedAttachment.Transactions);
        var savedTransaction = savedAttachment.Transactions.First();
        Assert.AreEqual(transaction.TransactionId, savedTransaction.TransactionId);
        Assert.AreEqual(attachment.AttachmentId, savedTransaction.AttachmentId);
    }

    private async Task<FirebirdDatabase> CreateTestDatabaseAsync()
    {
        var database = new FirebirdDatabase
        {
            Name = $"Test DB {Guid.NewGuid()}",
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

        _dbContext.FirebirdDatabases.Add(database);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);
        return database;
    }

    private async Task<FBMonitoringRun> CreateTestMonitoringRunAsync(Guid databaseId)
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
