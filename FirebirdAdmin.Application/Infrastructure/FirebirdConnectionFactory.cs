using System;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Configuration;

namespace FirebirdAdmin.Application.Infrastructure;

public class FirebirdConnectionFactory
{
    private readonly IConfiguration _configuration;

    public FirebirdConnectionFactory(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IDbConnection CreateConnection()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        return new FbConnection(connectionString);
    }
}
