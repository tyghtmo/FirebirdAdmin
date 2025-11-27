using FirebirdAdmin.Domain;
using FirebirdAdmin.DTOs;
using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Services.Repositories;
using FirebirdAdmin.Services.Security;
using Gridify;
using Microsoft.AspNetCore.Mvc;

namespace FirebirdAdmin.Endpoints;

public static class DatabaseEndpoints
{
    public static void MapDatabaseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/databases")
            .WithTags("Databases");

        group.MapGet("/", GetAllDatabases);
        group.MapGet("/{id}", GetDatabaseById);
        group.MapPost("/", CreateDatabase);
        group.MapPut("/{id}", UpdateDatabase);
        group.MapDelete("/{id}", DeleteDatabase);
        group.MapPost("/{id}/test-connection", TestConnection);
    }

    private static async Task<IResult> GetAllDatabases(
        [AsParameters] GridifyQuery query,
        IDatabaseRepository repository,
        CancellationToken cancellationToken)
    {
        var result = await repository.GetAllAsync(query, cancellationToken);
        var dtos = result.Data.Select(db => new DatabaseSummaryDto(
            db.Id,
            db.Name,
            db.Server,
            db.DatabasePath,
            db.PollingIntervalSeconds
        ));

        return Results.Ok(new Paging<DatabaseSummaryDto>(result.Count, dtos));
    }

    private static async Task<IResult> GetDatabaseById(
        Guid id,
        IDatabaseRepository repository,
        CancellationToken cancellationToken)
    {
        var db = await repository.GetByIdAsync(id, cancellationToken);

        if (db == null)
        {
            return Results.NotFound();
        }

        var dto = new DatabaseDetailDto(
            db.Id,
            db.Name,
            db.DatabasePath,
            db.Server,
            db.Port,
            db.Username,
            db.Charset,
            db.Role,
            db.Dialect,
            db.ConnectionTimeout,
            db.PollingIntervalSeconds
        );

        return Results.Ok(dto);
    }

    private static async Task<IResult> CreateDatabase(
        [FromBody] CreateDatabaseDto dto,
        IDatabaseRepository repository,
        ICredentialManager credentialManager,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) ||
            string.IsNullOrWhiteSpace(dto.Server) ||
            string.IsNullOrWhiteSpace(dto.DatabasePath) ||
            string.IsNullOrWhiteSpace(dto.Username) ||
            dto.Port <= 0 ||
            dto.PollingIntervalSeconds <= 0)
        {
            return Results.BadRequest("Invalid input data.");
        }

        var database = new FirebirdDatabase
        {
            Name = dto.Name,
            DatabasePath = dto.DatabasePath,
            Server = dto.Server,
            Port = dto.Port,
            Username = dto.Username,
            EncryptedPassword = credentialManager.Encrypt(dto.Password),
            Charset = dto.Charset,
            Role = dto.Role,
            Dialect = dto.Dialect,
            ConnectionTimeout = dto.ConnectionTimeout,
            PollingIntervalSeconds = dto.PollingIntervalSeconds
        };

        await repository.AddAsync(database, cancellationToken);

        var resultDto = new DatabaseDetailDto(
            database.Id,
            database.Name,
            database.DatabasePath,
            database.Server,
            database.Port,
            database.Username,
            database.Charset,
            database.Role,
            database.Dialect,
            database.ConnectionTimeout,
            database.PollingIntervalSeconds
        );

        return Results.Created($"/api/databases/{database.Id}", resultDto);
    }

    private static async Task<IResult> UpdateDatabase(
        Guid id,
        [FromBody] UpdateDatabaseDto dto,
        IDatabaseRepository repository,
        ICredentialManager credentialManager,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) ||
            string.IsNullOrWhiteSpace(dto.Server) ||
            string.IsNullOrWhiteSpace(dto.DatabasePath) ||
            string.IsNullOrWhiteSpace(dto.Username) ||
            dto.Port <= 0 ||
            dto.PollingIntervalSeconds <= 0)
        {
            return Results.BadRequest("Invalid input data.");
        }

        var database = await repository.GetByIdAsync(id, cancellationToken);

        if (database == null)
        {
            return Results.NotFound();
        }

        database.Name = dto.Name;
        database.DatabasePath = dto.DatabasePath;
        database.Server = dto.Server;
        database.Port = dto.Port;
        database.Username = dto.Username;
        
        if (!string.IsNullOrEmpty(dto.Password))
        {
            database.EncryptedPassword = credentialManager.Encrypt(dto.Password);
        }

        database.Charset = dto.Charset;
        database.Role = dto.Role;
        database.Dialect = dto.Dialect;
        database.ConnectionTimeout = dto.ConnectionTimeout;
        database.PollingIntervalSeconds = dto.PollingIntervalSeconds;

        await repository.UpdateAsync(database, cancellationToken);

        var resultDto = new DatabaseDetailDto(
            database.Id,
            database.Name,
            database.DatabasePath,
            database.Server,
            database.Port,
            database.Username,
            database.Charset,
            database.Role,
            database.Dialect,
            database.ConnectionTimeout,
            database.PollingIntervalSeconds
        );

        return Results.Ok(resultDto);
    }

    private static async Task<IResult> DeleteDatabase(
        Guid id,
        IDatabaseRepository repository,
        CancellationToken cancellationToken)
    {
        var database = await repository.GetByIdAsync(id, cancellationToken);

        if (database == null)
        {
            return Results.NotFound();
        }

        await repository.DeleteAsync(database, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> TestConnection(
        Guid id,
        IDatabaseRepository repository,
        FirebirdConnectionFactory connectionFactory,
        CancellationToken cancellationToken)
    {
        var database = await repository.GetByIdAsync(id, cancellationToken);

        if (database == null)
        {
            return Results.NotFound();
        }

        try
        {
            using var connection = connectionFactory.CreateConnection(database);
            connection.Open();
            return Results.Ok(new ConnectionResultDto(true, "Connection successful."));
        }
        catch (Exception ex)
        {
            return Results.Ok(new ConnectionResultDto(false, $"Connection failed: {ex.Message}"));
        }
    }
}
