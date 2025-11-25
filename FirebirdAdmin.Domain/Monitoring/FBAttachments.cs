using System;
using System.Collections.Generic;

namespace FirebirdAdmin.Domain.Monitoring
{
    public class FBAttachments : MonitoringBaseEntity
    {
        public long AttachmentId { get; set; }
        public int? ServerPid { get; set; }
        public short? State { get; set; }
        public string? AttachmentName { get; set; }
        public string? User { get; set; }
        public string? Role { get; set; }
        public string? RemoteProtocol { get; set; }
        public string? RemoteAddress { get; set; }
        public int? RemotePid { get; set; }
        public short? CharacterSetId { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
        public short? GarbageCollection { get; set; }
        public string? RemoteProcess { get; set; }
        public int? StatId { get; set; }
        public string? ClientVersion { get; set; }
        public string? RemoteVersion { get; set; }
        public string? RemoteHost { get; set; }
        public string? RemoteOsUser { get; set; }
        public string? AuthMethod { get; set; }
        public short? SystemFlag { get; set; }
        public int? IdleTimeout { get; set; }
        public DateTimeOffset? IdleTimer { get; set; }
        public int? StatementTimeout { get; set; }
        public bool? WireCompressed { get; set; }
        public bool? WireEncrypted { get; set; }
        public string? WireCryptPlugin { get; set; }
        public string? SessionTimezone { get; set; }
        public int? ParallelWorkers { get; set; }

        public virtual ICollection<FBTransactions> Transactions { get; set; } = new List<FBTransactions>();
    }
}
