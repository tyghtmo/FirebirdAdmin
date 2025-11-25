using System;

namespace FirebirdAdmin.Domain.Monitoring
{
    public class FBTransactions : MonitoringBaseEntity
    {
        public long TransactionId { get; set; }
        public long AttachmentId { get; set; }
        public short State { get; set; }
        public DateTimeOffset Timestamp { get; set; }
        public long TopTransaction { get; set; }
        public long OldestTransaction { get; set; }
        public long OldestActive { get; set; }
        public short IsolationMode { get; set; }
        public short LockTimeout { get; set; }
        public short ReadOnly { get; set; }
        public short AutoCommit { get; set; }
        public short AutoUndo { get; set; }
        public int StatId { get; set; }

        public virtual FBAttachments Attachment { get; set; } = null!;
    }
}
