namespace FirebirdAdmin.DTOs;

public record DatabaseSummaryDto(
    Guid Id,
    string Name,
    string Server,
    string DatabasePath,
    int PollingIntervalSeconds
);

public record DatabaseDetailDto(
    Guid Id,
    string Name,
    string DatabasePath,
    string Server,
    int Port,
    string Username,
    string Charset,
    string Role,
    int Dialect,
    int ConnectionTimeout,
    int PollingIntervalSeconds
);


public record CreateDatabaseDto(
    string Name,
    string DatabasePath,
    string Server,
    int Port,
    string Username,
    string Password,
    string Charset,
    string Role,
    int Dialect,
    int ConnectionTimeout,
    int PollingIntervalSeconds
);

public record UpdateDatabaseDto(
    string Name,
    string DatabasePath,
    string Server,
    int Port,
    string Username,
    string? Password,
    string Charset,
    string Role,
    int Dialect,
    int ConnectionTimeout,
    int PollingIntervalSeconds
);

public record ConnectionResultDto(
    bool Success,
    string Message
);
