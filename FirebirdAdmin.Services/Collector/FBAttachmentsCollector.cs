using Dapper;
using FirebirdAdmin.Services.Collector.FBModels;
using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Domain.Monitoring;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Extensions.Logging;

using FirebirdAdmin.Persistence;
using FirebirdSql.Data.Types;

namespace FirebirdAdmin.Services.Collector
{
    public partial class FBAttachmentsCollector(FirebirdConnectionFactory connectionFactory, FirebirdAdminDbContext dbContext, ILogger<FBAttachmentsCollector> logger)
        : FBBaseCollector<FBAttachments>(connectionFactory, dbContext, logger)
    {
        protected override async Task<List<FBAttachments>> CollectInternalAsync(FBMonitoringRun monitoringRun, FbConnection connection, CancellationToken cancellationToken)
        {
            var sql = @"
            SELECT 
                MON$ATTACHMENT_ID AS AttachmentId,
                MON$SERVER_PID AS ServerPid,
                MON$STATE AS State,
                MON$ATTACHMENT_NAME AS AttachmentName,
                MON$USER AS ""User"",
                MON$ROLE AS Role,
                MON$REMOTE_PROTOCOL AS RemoteProtocol,
                MON$REMOTE_ADDRESS AS RemoteAddress,
                MON$REMOTE_PID AS RemotePid,
                MON$CHARACTER_SET_ID AS CharacterSetId,
                MON$TIMESTAMP AS ""Timestamp"",
                MON$GARBAGE_COLLECTION AS GarbageCollection,
                MON$REMOTE_PROCESS AS RemoteProcess,
                MON$STAT_ID AS StatId,
                MON$CLIENT_VERSION AS ClientVersion,
                MON$REMOTE_VERSION AS RemoteVersion,
                MON$REMOTE_HOST AS RemoteHost,
                MON$REMOTE_OS_USER AS RemoteOsUser,
                MON$AUTH_METHOD AS AuthMethod,
                MON$SYSTEM_FLAG AS SystemFlag,
                MON$IDLE_TIMEOUT AS IdleTimeout,
                MON$IDLE_TIMER AS IdleTimer,
                MON$STATEMENT_TIMEOUT AS StatementTimeout,
                MON$WIRE_COMPRESSED AS WireCompressed,
                MON$WIRE_ENCRYPTED AS WireEncrypted,
                MON$WIRE_CRYPT_PLUGIN AS WireCryptPlugin,
                MON$SESSION_TIMEZONE AS SessionTimezone,
                MON$PARALLEL_WORKERS AS ParallelWorkers
            FROM MON$ATTACHMENTS
            WHERE MON$ATTACHMENT_ID <> CURRENT_CONNECTION";

            var attachments = await connection.QueryAsync<FBAttachmentDBModel>(new CommandDefinition(sql, cancellationToken: cancellationToken));

            return [.. attachments.Select(a => new FBAttachments
            {
                DatabaseId = monitoringRun.DatabaseId,
                MonitoringRunId = monitoringRun.Id,
                AttachmentId = a.AttachmentId,
                ServerPid = a.ServerPid,
                State = a.State,
                AttachmentName = a.AttachmentName,
                User = a.User,
                Role = a.Role,
                RemoteProtocol = a.RemoteProtocol,
                RemoteAddress = a.RemoteAddress,
                RemotePid = a.RemotePid,
                CharacterSetId = a.CharacterSetId,
                Timestamp = ConvertToDateTimeOffset(a.Timestamp),
                GarbageCollection = a.GarbageCollection,
                RemoteProcess = a.RemoteProcess,
                StatId = a.StatId,
                ClientVersion = a.ClientVersion,
                RemoteVersion = a.RemoteVersion,
                RemoteHost = a.RemoteHost,
                RemoteOsUser = a.RemoteOsUser,
                AuthMethod = a.AuthMethod,
                SystemFlag = a.SystemFlag,
                IdleTimeout = a.IdleTimeout,
                IdleTimer = a.IdleTimer.HasValue ? ConvertToDateTimeOffset(a.IdleTimer.Value) : (DateTimeOffset?)null,
                StatementTimeout = a.StatementTimeout,
                WireCompressed = a.WireCompressed.HasValue ? a.WireCompressed.Value == 1 : null,
                WireEncrypted = a.WireEncrypted.HasValue ? a.WireEncrypted.Value == 1 : null,
                WireCryptPlugin = a.WireCryptPlugin,
                SessionTimezone = a.SessionTimezone,
                ParallelWorkers = a.ParallelWorkers
            })];
        }

        private static DateTimeOffset ConvertToDateTimeOffset(FbZonedDateTime fbZonedDateTime)
        {
            var dateTime = fbZonedDateTime.DateTime;
            var offset = fbZonedDateTime.Offset;

            if (offset is null)
            {
                return new DateTimeOffset(dateTime, TimeSpan.Zero);
            }
            else
            {
                return new DateTimeOffset(dateTime, offset.Value);
            }
        }
    }
}
