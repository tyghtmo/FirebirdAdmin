using Testcontainers.PostgreSql;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Volumes;

namespace FirebirdAdmin.IntegrationTests;

public abstract class IntegrationTestBase
{
    protected readonly PostgreSqlContainer _postgresContainer;
    protected readonly IContainer _firebirdContainer;
    protected readonly IVolume  _firebirdVolume;

    protected const string FIREBIRD_ROOT_PASSWORD = "masterkey";
    protected const string FIREBIRD_IMAGE = "firebirdsql/firebird:5";
    protected const string FIREBIRD_DATABASE = "test.fdb";
    protected const string FIREBIRD_DATABASE_PATH = "/var/lib/firebird/data/test.fdb";
    protected const string FIREBIRD_DEFAULT_CHARSET = "UTF8";
    protected const int FIREBIRD_PORT = 3050;

    public IntegrationTestBase()
    {
        _postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:15-alpine")
            .Build();

        _firebirdVolume = new VolumeBuilder()
            .WithName($"firebird-data-volume{Guid.NewGuid()}")
            .Build();

        _firebirdContainer = new ContainerBuilder()
            .WithImage(FIREBIRD_IMAGE)
            .WithEnvironment("FIREBIRD_ROOT_PASSWORD", FIREBIRD_ROOT_PASSWORD)
            .WithEnvironment("FIREBIRD_DATABASE", FIREBIRD_DATABASE)
            .WithEnvironment("FIREBIRD_DEFAULT_CHARSET", FIREBIRD_DEFAULT_CHARSET)
            .WithPortBinding(FIREBIRD_PORT, true)
            .WithVolumeMount(_firebirdVolume, "/var/lib/firebird/data")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(FIREBIRD_PORT))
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
        await _firebirdVolume.DisposeAsync();
    }

    protected string GetPostgresConnectionString()
    {
        return _postgresContainer.GetConnectionString();
    }

    protected string GetFirebirdConnectionString()
    {
        var host = _firebirdContainer.Hostname;
        var port = _firebirdContainer.GetMappedPublicPort(3050);
        return $"User=SYSDBA;Password=masterkey;Database={host}/{port}:{FIREBIRD_DATABASE_PATH};DataSource={host};Port={port};Dialect=3;Charset=NONE;Role=;Connection lifetime=15;Pooling=true;MinPoolSize=0;MaxPoolSize=50;Packet Size=8192;ServerType=0;";
    }
}
