using Testcontainers.PostgreSql;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Builders;

namespace FirebirdAdmin.IntegrationTests;

public abstract class IntegrationTestBase
{
    protected readonly PostgreSqlContainer _postgresContainer;
    protected readonly IContainer _firebirdContainer;

    public IntegrationTestBase()
    {
        _postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:15-alpine")
            .Build();

        _firebirdContainer = new ContainerBuilder()
            .WithImage("firebirdsql/firebird:3.0")
            .WithEnvironment("ISC_PASSWORD", "masterkey")
            .WithPortBinding(3050, 3050)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged(".*Firebird TCP/IP wait.*"))
            .Build();
    }

    [TestInitialize]
    public virtual async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();
        await _firebirdContainer.StartAsync();
    }

    [TestCleanup]
    public virtual async Task DisposeAsync()
    {
        await _postgresContainer.DisposeAsync();
        await _firebirdContainer.DisposeAsync();
    }

    protected string GetPostgresConnectionString()
    {
        return _postgresContainer.GetConnectionString();
    }

    protected string GetFirebirdConnectionString()
    {
        var host = _firebirdContainer.Hostname;
        var port = _firebirdContainer.GetMappedPublicPort(3050);
        return $"User=SYSDBA;Password=masterkey;Database={host}/{port}:/firebird/data/test.fdb;DataSource={host};Port={port};Dialect=3;Charset=NONE;Role=;Connection lifetime=15;Pooling=true;MinPoolSize=0;MaxPoolSize=50;Packet Size=8192;ServerType=0;";
    }
}
