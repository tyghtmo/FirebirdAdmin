using Dapper;
using FirebirdAdmin.Application.Collector.FBModels;
using FirebirdAdmin.Application.Infrastructure;
using FirebirdAdmin.Application.Models.Monitoring;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Logging;

namespace FirebirdAdmin.Application.Collector
{
    public class FBTransactionsCollector(FirebirdConnectionFactory connectionFactory, ILogger<FBTransactionsCollector> logger) 
        : FBBaseCollector<FBTransactions>(connectionFactory, logger)
    {
        protected override async Task<List<FBTransactions>> CollectInternalAsync(Guid databaseId, FbConnection connection, CancellationToken cancellationToken)
        {
            var sql = @"
            SELECT 
                MON$TRANSACTION_ID AS TransactionId, 
                MON$ATTACHMENT_ID AS AttachmentId, 
                MON$STATE AS State, 
                MON$TIMESTAMP AS Timestamp, 
                MON$TOP_TRANSACTION AS TopTransaction, 
                MON$OLDEST_TRANSACTION AS OldestTransaction, 
                MON$OLDEST_ACTIVE AS OldestActive, 
                MON$ISOLATION_MODE AS IsolationMode, 
                MON$LOCK_TIMEOUT AS LockTimeout, 
                MON$READ_ONLY AS ReadOnly, 
                MON$AUTO_COMMIT AS AutoCommit, 
                MON$AUTO_UNDO AS AutoUndo, 
                MON$STAT_ID AS StatId
            FROM MON$TRANSACTIONS";

            var transactions = await connection.QueryAsync<FBTransactionDBModel>(new CommandDefinition(sql, cancellationToken: cancellationToken));

            return [.. transactions.Select(t => new FBTransactions
            {
                DatabaseId = databaseId,
                RecordedAt = DateTimeOffset.UtcNow,
                TransactionId = t.TransactionId,
                AttachmentId = t.AttachmentId,
                State = t.State,
                Timestamp = t.Timestamp,
                TopTransaction = t.TopTransaction,
                OldestTransaction = t.OldestTransaction,
                OldestActive = t.OldestActive,
                IsolationMode = t.IsolationMode,
                LockTimeout = t.LockTimeout,
                ReadOnly = t.ReadOnly,
                AutoCommit = t.AutoCommit,
                AutoUndo = t.AutoUndo,
                StatId = t.StatId
            })];
        }
    }
}
