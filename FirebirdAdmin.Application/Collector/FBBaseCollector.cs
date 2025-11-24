using System;
using FirebirdAdmin.Application.Infrastructure;
using FirebirdAdmin.Application.Models.Monitoring;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Logging;

namespace FirebirdAdmin.Application.Collector
{
    public abstract class FBBaseCollector<T>(FirebirdConnectionFactory connectionFactory, ILogger logger) : ICollector<T> where T : MonitoringBaseEntity
    {
        private readonly FirebirdConnectionFactory _connectionFactory = connectionFactory;
        private readonly ILogger _logger = logger;

        public async Task<List<T>> CollectAsync(Guid databaseId, CancellationToken cancellationToken)
        {
            _logStartingCollection(_logger, databaseId, null);

            await using var connection = _connectionFactory.CreateConnection() as FbConnection;
            if (connection == null)
            {
                _logFailedToCreateConnection(_logger, null);
                throw new InvalidOperationException("Failed to create a Firebird connection.");
            }

            await connection.OpenAsync(cancellationToken);
            var result = await CollectInternalAsync(databaseId, connection, cancellationToken);
            _logCompletedCollection(_logger, databaseId, null);
            return result;
        }

        protected abstract Task<List<T>> CollectInternalAsync(Guid databaseId, FbConnection connection, CancellationToken cancellationToken);
    
        # region Logging
    
        private static readonly Action<ILogger, Guid, Exception?> _logStartingCollection = LoggerMessage.Define<Guid>(
            LogLevel.Information,
            new EventId(1, nameof(CollectAsync)),
            "Starting collection for database {DatabaseId}");

        private static readonly Action<ILogger, Exception?> _logFailedToCreateConnection = LoggerMessage.Define(
            LogLevel.Error,
            new EventId(2, nameof(CollectAsync)),
            "Failed to create a Firebird connection.");

        private static readonly Action<ILogger, Guid, Exception?> _logCompletedCollection = LoggerMessage.Define<Guid>(
            LogLevel.Information,
            new EventId(3, nameof(CollectAsync)),
            "Completed collection for database {DatabaseId}");

        # endregion
    }
}
