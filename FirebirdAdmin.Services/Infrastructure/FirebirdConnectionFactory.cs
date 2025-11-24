using System;
using System.Data;
using FirebirdAdmin.Domain;
using FirebirdAdmin.Services.Security;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Configuration;

namespace FirebirdAdmin.Services.Infrastructure
{
    public class FirebirdConnectionFactory(ICredentialManager credentialManager)
    {
        private readonly ICredentialManager _credentialManager = credentialManager;

        public IDbConnection CreateConnection(FirebirdDatabase database)
        {
            var builder = new FbConnectionStringBuilder
            {
                Database = database.DatabasePath,
                DataSource = database.Server,
                Port = database.Port,
                UserID = database.Username,
                Password = _credentialManager.Decrypt(database.EncryptedPassword),
                Charset = database.Charset,
                Role = database.Role,
                Dialect = database.Dialect,
                ConnectionTimeout = database.ConnectionTimeout
            };

            return new FbConnection(builder.ToString());
        }
    }
}
