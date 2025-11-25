using System;

namespace FirebirdAdmin.Domain
{
    public class FirebirdDatabase : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string DatabasePath { get; set; } = string.Empty;
        public string Server { get; set; } = string.Empty;
        public int Port { get; set; }
        public string Username { get; set; } = string.Empty;
        public string EncryptedPassword { get; set; } = string.Empty;
        public string Charset { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int Dialect { get; set; }
        public int ConnectionTimeout { get; set; }
        public int PollingIntervalSeconds { get; set; } = 60;
    }
}
