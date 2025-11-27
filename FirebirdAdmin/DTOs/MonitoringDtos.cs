namespace FirebirdAdmin.DTOs;

public record CollectRequestDto(
    Guid? DatabaseId
);

public record CollectionResultDto(
    Guid MonitoringRunId,
    string StatusEndpoint
);

public record MonitoringRunDto(
    Guid Id,
    Guid DatabaseId,
    string DatabaseName,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    int AttachmentCount,
    int TransactionCount
);

public record MonitoringRunDetailDto(
    Guid Id,
    Guid DatabaseId,
    string DatabaseName,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    int AttachmentCount,
    int TransactionCount
);

public record AttachmentDto(
    Guid Id,
    long AttachmentId,
    int? ServerPid,
    short? State,
    string? AttachmentName,
    string? User,
    string? Role,
    string? RemoteProtocol,
    string? RemoteAddress,
    int? RemotePid,
    DateTimeOffset? Timestamp,
    string? RemoteProcess,
    string? ClientVersion,
    string? RemoteVersion,
    string? RemoteHost,
    string? RemoteOsUser,
    string? AuthMethod,
    short? SystemFlag,
    int? IdleTimeout,
    DateTimeOffset? IdleTimer,
    int? StatementTimeout,
    bool? WireCompressed,
    bool? WireEncrypted,
    string? WireCryptPlugin,
    string? SessionTimezone,
    int TransactionCount
);

public record TransactionDto(
    Guid Id,
    long TransactionId,
    long AttachmentId,
    short State,
    DateTimeOffset Timestamp,
    long TopTransaction,
    long OldestTransaction,
    long OldestActive,
    short IsolationMode,
    short LockTimeout,
    short ReadOnly,
    short AutoCommit,
    short AutoUndo,
    int StatId
);
