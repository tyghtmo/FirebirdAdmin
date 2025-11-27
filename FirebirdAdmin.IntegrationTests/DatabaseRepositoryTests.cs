using FirebirdAdmin.Domain;
using FirebirdAdmin.Persistence;
using FirebirdAdmin.Services.Repositories;
using Gridify;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.IntegrationTests;

[TestClass]
public class DatabaseRepositoryTests : IntegrationTestBase
{
    private FirebirdAdminDbContext _dbContext = null!;
    private DatabaseRepository _repository = null!;

    [TestInitialize]
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        var options = new DbContextOptionsBuilder<FirebirdAdminDbContext>()
            .UseNpgsql(_postgresContainer.GetConnectionString())
            .Options;

        _dbContext = new FirebirdAdminDbContext(options);
        await _dbContext.Database.MigrateAsync(TestContext.CancellationToken);

        _repository = new DatabaseRepository(_dbContext);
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
    public async Task AddAsync_ShouldAddDatabase()
    {
        // Arrange
        var database = new FirebirdDatabase
        {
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

        // Act
        var result = await _repository.AddAsync(database, TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreNotEqual(Guid.Empty, result.Id);
        
        var savedDb = await _dbContext.FirebirdDatabases.FindAsync(new object[] { result.Id }, cancellationToken: TestContext.CancellationToken);
        Assert.IsNotNull(savedDb);
        Assert.AreEqual("Test DB", savedDb.Name);
    }

    [TestMethod]
    public async Task GetByIdAsync_ShouldReturnDatabase_WhenExists()
    {
        // Arrange
        var database = new FirebirdDatabase
        {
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
        _dbContext.FirebirdDatabases.Add(database);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var result = await _repository.GetByIdAsync(database.Id, TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(database.Id, result.Id);
        Assert.AreEqual("Test DB", result.Name);
    }

    [TestMethod]
    public async Task GetByIdAsync_ShouldReturnNull_WhenDoesNotExist()
    {
        // Act
        var result = await _repository.GetByIdAsync(Guid.NewGuid(), TestContext.CancellationToken);

        // Assert
        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task GetAllAsync_ShouldReturnAllDatabases()
    {
        // Arrange
        var db1 = new FirebirdDatabase { Name = "DB 1", DatabasePath = "path1", Server = "srv1", Username = "u1", EncryptedPassword = "p1" };
        var db2 = new FirebirdDatabase { Name = "DB 2", DatabasePath = "path2", Server = "srv2", Username = "u2", EncryptedPassword = "p2" };
        
        _dbContext.FirebirdDatabases.AddRange(db1, db2);
        await _dbContext.SaveChangesAsync(TestContext.CancellationToken);

        // Act
        var result = await _repository.GetAllAsync(new GridifyQuery { Page = 1, PageSize = 10 }, TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(2, result.Data.Count());
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldUpdateDatabase()
    {
        // Arrange
        var database = new FirebirdDatabase
        {
            Name = "Original Name",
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

        // Act
        database.Name = "Updated Name";
        await _repository.UpdateAsync(database, TestContext.CancellationToken);

        // Assert
        var updatedDb = await _dbContext.FirebirdDatabases.FindAsync(new object[] { database.Id }, cancellationToken: TestContext.CancellationToken);
        Assert.IsNotNull(updatedDb);
        Assert.AreEqual("Updated Name", updatedDb.Name);
    }

    [TestMethod]
    public async Task DeleteAsync_ShouldRemoveDatabase()
    {
        // Arrange
        var database = new FirebirdDatabase
        {
            Name = "To Delete",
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

        // Act
        await _repository.DeleteAsync(database, TestContext.CancellationToken);

        // Assert
        var deletedDb = await _dbContext.FirebirdDatabases.FindAsync(new object[] { database.Id }, cancellationToken: TestContext.CancellationToken);
        Assert.IsNull(deletedDb);
    }

    public TestContext TestContext { get; set; }
}
