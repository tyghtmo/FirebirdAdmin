using FirebirdAdmin.Domain;
using FirebirdAdmin.Domain.Monitoring;
using FirebirdAdmin.Persistence;
using FirebirdAdmin.Services.Repositories;
using Gridify;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.IntegrationTests;

[TestClass]
public class MonitoringRepositoryTests : IntegrationTestBase
{
    private FirebirdAdminDbContext _dbContext = null!;
    private MonitoringRepository _repository = null!;
    private FirebirdDatabase _testDatabase = null!;

    [TestInitialize]
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        var options = new DbContextOptionsBuilder<FirebirdAdminDbContext>()
            .UseNpgsql(_postgresContainer.GetConnectionString())
            .Options;

        _dbContext = new FirebirdAdminDbContext(options);
        await _dbContext.Database.MigrateAsync(TestContext.CancellationToken);

        _repository = new MonitoringRepository(_dbContext);

        // Create a test database for foreign key relationships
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
        _dbContext.FirebirdDatabases.Add(_testDatabase);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);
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

    #region GetMonitoringRunsByDatabaseAsync Tests

    [TestMethod]
    public async Task GetMonitoringRunsByDatabaseAsync_ShouldReturnEmptyPaging_WhenNoRuns()
    {
        // Arrange
        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetMonitoringRunsByDatabaseAsync(
            _testDatabase.Id, 
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
        Assert.IsNotNull(result.Data);
        Assert.AreEqual(0, result.Data.Count());
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabaseAsync_ShouldReturnRuns_WhenRunsExist()
    {
        // Arrange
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

        _dbContext.FBMonitoringRuns.AddRange(run1, run2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetMonitoringRunsByDatabaseAsync(
            _testDatabase.Id, 
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(2, result.Data.Count());
        Assert.IsTrue(result.Data.All(r => r.DatabaseId == _testDatabase.Id));
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabaseAsync_ShouldFilterByDatabase()
    {
        // Arrange
        var otherDatabase = new FirebirdDatabase
        {
            Id = Guid.NewGuid(),
            Name = "Other DB",
            DatabasePath = "/path/to/other.fdb",
            Server = "localhost",
            Username = "SYSDBA",
            EncryptedPassword = "encrypted"
        };
        _dbContext.FirebirdDatabases.Add(otherDatabase);

        var run1 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        var run2 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = otherDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };

        _dbContext.FBMonitoringRuns.AddRange(run1, run2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetMonitoringRunsByDatabaseAsync(
            _testDatabase.Id, 
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(run1.Id, result.Data.First().Id);
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabaseAsync_ShouldSupportPagination()
    {
        // Arrange
        var runs = Enumerable.Range(0, 15).Select(i => new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-i)
        }).ToList();

        _dbContext.FBMonitoringRuns.AddRange(runs);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetMonitoringRunsByDatabaseAsync(
            _testDatabase.Id, 
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(15, result.Count);
        Assert.AreEqual(10, result.Data.Count());
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabaseAsync_ShouldSupportOrdering()
    {
        // Arrange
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

        _dbContext.FBMonitoringRuns.AddRange(run1, run2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10, OrderBy = "StartedAt desc" };

        // Act
        var result = await _repository.GetMonitoringRunsByDatabaseAsync(
            _testDatabase.Id, 
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(run2.Id, result.Data.First().Id); // Most recent first
    }

    [TestMethod]
    public async Task GetMonitoringRunsByDatabaseAsync_ShouldIncludeDatabase()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };

        _dbContext.FBMonitoringRuns.Add(run);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetMonitoringRunsByDatabaseAsync(
            _testDatabase.Id, 
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        var firstRun = result.Data.First();
        Assert.IsNotNull(firstRun.Database);
        Assert.AreEqual(_testDatabase.Name, firstRun.Database.Name);
    }

    #endregion

    #region GetMonitoringRunByIdAsync Tests

    [TestMethod]
    public async Task GetMonitoringRunByIdAsync_ShouldReturnRun_WhenExists()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow,
            CompletedAt = DateTimeOffset.UtcNow.AddMinutes(5)
        };

        _dbContext.FBMonitoringRuns.Add(run);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var result = await _repository.GetMonitoringRunByIdAsync(run.Id, TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(run.Id, result.Id);
        Assert.AreEqual(run.DatabaseId, result.DatabaseId);
        // Use tolerance for DateTimeOffset comparison due to precision differences
        Assert.IsTrue((result.StartedAt - run.StartedAt).Duration() < TimeSpan.FromSeconds(1));
        Assert.IsTrue((result.CompletedAt!.Value - run.CompletedAt!.Value).Duration() < TimeSpan.FromSeconds(1));
    }

    [TestMethod]
    public async Task GetMonitoringRunByIdAsync_ShouldReturnNull_WhenDoesNotExist()
    {
        // Act
        var result = await _repository.GetMonitoringRunByIdAsync(Guid.NewGuid(), TestContext.CancellationToken);

        // Assert
        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task GetMonitoringRunByIdAsync_ShouldIncludeDatabase()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };

        _dbContext.FBMonitoringRuns.Add(run);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var result = await _repository.GetMonitoringRunByIdAsync(run.Id, TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsNotNull(result.Database);
        Assert.AreEqual(_testDatabase.Name, result.Database.Name);
    }

    #endregion

    #region GetAttachmentsByMonitoringRunAsync Tests

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRunAsync_ShouldReturnEmptyPaging_WhenNoAttachments()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetAttachmentsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
        Assert.IsNotNull(result.Data);
        Assert.AreEqual(0, result.Data.Count());
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRunAsync_ShouldReturnAttachments_WhenExist()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

        var attachment1 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA",
            RemoteAddress = "192.168.1.1"
        };
        var attachment2 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 2,
            User = "APP_USER",
            RemoteAddress = "192.168.1.2"
        };

        _dbContext.FBAttachments.AddRange(attachment1, attachment2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetAttachmentsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(2, result.Data.Count());
        Assert.IsTrue(result.Data.All(a => a.MonitoringRunId == run.Id));
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRunAsync_ShouldFilterByMonitoringRunAndDatabase()
    {
        // Arrange
        var run1 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        var run2 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.AddRange(run1, run2);

        var attachment1 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run1.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        var attachment2 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run2.Id,
            AttachmentId = 2,
            User = "APP_USER"
        };

        _dbContext.FBAttachments.AddRange(attachment1, attachment2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetAttachmentsByMonitoringRunAsync(
            run1.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(attachment1.Id, result.Data.First().Id);
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRunAsync_ShouldSupportGridifyFiltering()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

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
            State = 2
        };

        _dbContext.FBAttachments.AddRange(attachment1, attachment2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10, Filter = "User=SYSDBA" };

        // Act
        var result = await _repository.GetAttachmentsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("SYSDBA", result.Data.First().User);
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRunAsync_ShouldIncludeTransactions()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        _dbContext.FBAttachments.Add(attachment);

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
        _dbContext.FBTransactions.Add(transaction);

        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetAttachmentsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        var firstAttachment = result.Data.First();
        Assert.IsNotNull(firstAttachment.Transactions);
        Assert.HasCount(1, firstAttachment.Transactions);
    }

    [TestMethod]
    public async Task GetAttachmentsByMonitoringRunAsync_ShouldSupportPagination()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

        var attachments = Enumerable.Range(1, 15).Select(i => new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = i,
            User = $"USER_{i}"
        }).ToList();

        _dbContext.FBAttachments.AddRange(attachments);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetAttachmentsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(15, result.Count);
        Assert.AreEqual(10, result.Data.Count());
    }

    #endregion

    #region GetTransactionsByMonitoringRunAsync Tests

    [TestMethod]
    public async Task GetTransactionsByMonitoringRunAsync_ShouldReturnEmptyPaging_WhenNoTransactions()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetTransactionsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
        Assert.IsNotNull(result.Data);
        Assert.AreEqual(0, result.Data.Count());
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRunAsync_ShouldReturnTransactions_WhenExist()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        _dbContext.FBAttachments.Add(attachment);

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

        _dbContext.FBTransactions.AddRange(transaction1, transaction2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetTransactionsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(2, result.Data.Count());
        Assert.IsTrue(result.Data.All(t => t.MonitoringRunId == run.Id));
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRunAsync_ShouldFilterByMonitoringRunAndDatabase()
    {
        // Arrange
        var run1 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        var run2 = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.AddRange(run1, run2);

        var attachment1 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run1.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        var attachment2 = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run2.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        _dbContext.FBAttachments.AddRange(attachment1, attachment2);

        var transaction1 = new FBTransactions
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run1.Id,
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
            MonitoringRunId = run2.Id,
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

        _dbContext.FBTransactions.AddRange(transaction1, transaction2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetTransactionsByMonitoringRunAsync(
            run1.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(transaction1.Id, result.Data.First().Id);
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRunAsync_ShouldSupportGridifyFiltering()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        _dbContext.FBAttachments.Add(attachment);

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

        _dbContext.FBTransactions.AddRange(transaction1, transaction2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10, Filter = "State=1" };

        // Act
        var result = await _repository.GetTransactionsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(100, result.Data.First().TransactionId);
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRunAsync_ShouldSupportOrdering()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        _dbContext.FBAttachments.Add(attachment);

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

        _dbContext.FBTransactions.AddRange(transaction1, transaction2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10, OrderBy = "TransactionId desc" };

        // Act
        var result = await _repository.GetTransactionsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(101, result.Data.First().TransactionId); // Highest transaction ID first
    }

    [TestMethod]
    public async Task GetTransactionsByMonitoringRunAsync_ShouldSupportPagination()
    {
        // Arrange
        var run = new FBMonitoringRun
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            StartedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FBMonitoringRuns.Add(run);

        var attachment = new FBAttachments
        {
            Id = Guid.NewGuid(),
            DatabaseId = _testDatabase.Id,
            MonitoringRunId = run.Id,
            AttachmentId = 1,
            User = "SYSDBA"
        };
        _dbContext.FBAttachments.Add(attachment);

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

        _dbContext.FBTransactions.AddRange(transactions);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        var query = new GridifyQuery { Page = 1, PageSize = 10 };

        // Act
        var result = await _repository.GetTransactionsByMonitoringRunAsync(
            run.Id, 
            _testDatabase.Id,
            query, 
            TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(15, result.Count);
        Assert.AreEqual(10, result.Data.Count());
    }

    #endregion

    public TestContext TestContext { get; set; }
}
