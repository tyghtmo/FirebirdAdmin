namespace FirebirdAdmin.Application.Collector.FBModels
{
    internal record FBTransactionDBModel {
        public long TransactionId { get; init; }
        public long AttachmentId { get; init; }
        public short State { get; init; }
        public DateTime Timestamp { get; init; }
        public long TopTransaction { get; init; }
        public long OldestTransaction { get; init; }
        public long OldestActive { get; init; }
        public short IsolationMode { get; init; }
        public short LockTimeout { get; init; }
        public short ReadOnly { get; init; }
        public short AutoCommit { get; init; }
        public short AutoUndo { get; init; }
        public int StatId { get; init; }
    }
}
