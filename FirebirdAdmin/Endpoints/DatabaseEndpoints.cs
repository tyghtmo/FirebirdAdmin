using FirebirdAdmin.Domain;
using FirebirdAdmin.DTOs;
using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Services.Repositories;
using FirebirdAdmin.Services.Security;
using Gridify;
using Microsoft.AspNetCore.Http.HttpResults;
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

    private static async Task<Ok<Paging<DatabaseSummaryDto>>> GetAllDatabases(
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

        return TypedResults.Ok(new Paging<DatabaseSummaryDto>(result.Count, dtos));
    }

    private static async Task<Results<Ok<DatabaseDetailDto>, NotFound>> GetDatabaseById(
        Guid id,
        IDatabaseRepository repository,
        CancellationToken cancellationToken)
    {
        var db = await repository.GetByIdAsync(id, cancellationToken);

        if (db == null)
        {
            return TypedResults.NotFound();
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

        return TypedResults.Ok(dto);
    }

    private static async Task<Results<Created<DatabaseDetailDto>, BadRequest<string>>> CreateDatabase(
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
            return TypedResults.BadRequest("Invalid input data.");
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

        return TypedResults.Created($"/api/databases/{database.Id}", resultDto);
    }

    private static async Task<Results<Ok<DatabaseDetailDto>, NotFound, BadRequest<string>>> UpdateDatabase(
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
            return TypedResults.BadRequest("Invalid input data.");
        }

        var database = await repository.GetByIdAsync(id, cancellationToken);

        if (database == null)
        {
            return TypedResults.NotFound();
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

        return TypedResults.Ok(resultDto);
    }

    private static async Task<Results<NoContent, NotFound>> DeleteDatabase(
        Guid id,
        IDatabaseRepository repository,
        CancellationToken cancellationToken)
    {
        var database = await repository.GetByIdAsync(id, cancellationToken);

        if (database == null)
        {
            return TypedResults.NotFound();
        }

        await repository.DeleteAsync(database, cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<ConnectionResultDto>, NotFound>> TestConnection(
        Guid id,
        IDatabaseRepository repository,
        FirebirdConnectionFactory connectionFactory,
        ILogger<FirebirdConnectionFactory> logger,
        CancellationToken cancellationToken)
    {
        var database = await repository.GetByIdAsync(id, cancellationToken);

        if (database == null)
        {
            return TypedResults.NotFound();
        }

        try
        {
            using var connection = connectionFactory.CreateConnection(database);
            connection.Open();
            return TypedResults.Ok(new ConnectionResultDto(true, "Connection successful."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Connection test failed for database {DatabaseId} ({DatabaseName})", id, database.Name);
            return TypedResults.Ok(new ConnectionResultDto(false, $"Connection failed: {ex.Message}"));
        }
    }
}
