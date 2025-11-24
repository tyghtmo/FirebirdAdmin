using System;

namespace FirebirdAdmin.Domain
{
    public class FirebirdDatabase : BaseEntity
    {
        public string Name { get; init; } = string.Empty;
        public string DatabasePath { get; init; } = string.Empty;
        public string Server { get; init; } = string.Empty;
        public int Port { get; init; }
        public string Username { get; init; } = string.Empty;
        public string EncryptedPassword { get; init; } = string.Empty;
        public string Charset { get; init; } = string.Empty;
        public string Role { get; init; } = string.Empty;
        public int Dialect { get; init; }
        public int ConnectionTimeout { get; init; }
        public int PollingIntervalSeconds { get; init; } = 60;
    }
}
