using Dapper;
using FirebirdAdmin.Services.Collector.FBModels;
using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Domain.Monitoring;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Logging;

using FirebirdAdmin.Persistence;

namespace FirebirdAdmin.Services.Collector
{
    public class FBTransactionsCollector(FirebirdConnectionFactory connectionFactory, FirebirdAdminDbContext dbContext, ILogger<FBTransactionsCollector> logger) 
        : FBBaseCollector<FBTransactions>(connectionFactory, dbContext, logger)
    {
        protected override async Task<List<FBTransactions>> CollectInternalAsync(FBMonitoringRun monitoringRun, FbConnection connection, CancellationToken cancellationToken)
        {
            var sql = @"
            SELECT 
                MON$TRANSACTION_ID AS TransactionId, 
                MON$ATTACHMENT_ID AS AttachmentId, 
                MON$STATE AS State, 
                MON$TIMESTAMP AS ""Timestamp"", 
                MON$TOP_TRANSACTION AS TopTransaction, 
                MON$OLDEST_TRANSACTION AS OldestTransaction, 
                MON$OLDEST_ACTIVE AS OldestActive, 
                MON$ISOLATION_MODE AS IsolationMode, 
                MON$LOCK_TIMEOUT AS LockTimeout, 
                MON$READ_ONLY AS ReadOnly, 
                MON$AUTO_COMMIT AS AutoCommit, 
                MON$AUTO_UNDO AS AutoUndo, 
                MON$STAT_ID AS StatId
            FROM MON$TRANSACTIONS
            WHERE MON$ATTACHMENT_ID <> CURRENT_CONNECTION";

            var transactions = await connection.QueryAsync<FBTransactionDBModel>(new CommandDefinition(sql, cancellationToken: cancellationToken));

            return [.. transactions.Select(t => new FBTransactions
            {
                DatabaseId = monitoringRun.DatabaseId,
                MonitoringRunId = monitoringRun.Id,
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
