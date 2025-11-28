using FirebirdAdmin.DTOs;
using FirebirdAdmin.Services.Collector;
using FirebirdAdmin.Services.Repositories;
using Gridify;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FirebirdAdmin.Endpoints;

public static class MonitoringEndpoints
{
    public static void MapMonitoringEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/monitoring")
            .WithTags("Monitoring");

        group.MapPost("/collect", TriggerCollection);

        var dbGroup = app.MapGroup("/api/databases/{id:guid}")
            .WithTags("Monitoring");

        dbGroup.MapGet("/monitoring-runs", GetMonitoringRunsByDatabase);

        var runGroup = app.MapGroup("/api/monitoring-runs/{id:guid}")
            .WithTags("Monitoring");

        runGroup.MapGet("", GetMonitoringRunById);
        runGroup.MapGet("/attachments", GetAttachmentsByMonitoringRun);
        runGroup.MapGet("/transactions", GetTransactionsByMonitoringRun);
    }

    private static async Task<Accepted> TriggerCollection(
        [FromBody] CollectRequestDto? request,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<IMonitoringCollector> logger,
        CancellationToken cancellationToken)
    {
        Guid? databaseId = request?.DatabaseId;

        // Start collection asynchronously with a new scope
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = serviceScopeFactory.CreateScope();
                var monitoringCollector = scope.ServiceProvider.GetRequiredService<IMonitoringCollector>();
                
                if (databaseId.HasValue)
                {
                    await monitoringCollector.CollectForDatabaseAsync(databaseId.Value, cancellationToken);
                }
                else
                {
                    await monitoringCollector.CollectAllAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred during monitoring collection{DatabaseInfo}",
                    databaseId.HasValue ? $" for database ID {databaseId.Value}" : string.Empty);
            }
        }, cancellationToken);

        // Return 202 Accepted with information on how to check status
        Uri statusUri = databaseId.HasValue 
            ? new Uri($"/api/databases/{databaseId.Value}/monitoring-runs", UriKind.Relative) 
            : new Uri("/api/monitoring-runs", UriKind.Relative);

        return TypedResults.Accepted(statusUri);
    }

    private static async Task<Results<Ok<Paging<MonitoringRunDto>>, NotFound>> GetMonitoringRunsByDatabase(
        Guid id,
        [AsParameters] GridifyQuery query,
        IMonitoringRepository repository,
        IDatabaseRepository databaseRepository,
        CancellationToken cancellationToken)
    {
        // Check if database exists
        var database = await databaseRepository.GetByIdAsync(id, cancellationToken);
        if (database == null)
        {
            return TypedResults.NotFound();
        }

        var result = await repository.GetMonitoringRunsByDatabaseAsync(id, query, cancellationToken);

        var dtos = new List<MonitoringRunDto>();
        
        foreach (var run in result.Data)
        {
            var attachments = await repository.GetAttachmentsByMonitoringRunAsync(
                run.Id, 
                run.DatabaseId,
                new GridifyQuery { PageSize = 1 }, 
                cancellationToken);
            var transactions = await repository.GetTransactionsByMonitoringRunAsync(
                run.Id, 
                run.DatabaseId,
                new GridifyQuery { PageSize = 1 }, 
                cancellationToken);

            dtos.Add(new MonitoringRunDto(
                run.Id,
                run.DatabaseId,
                run.Database.Name,
                run.StartedAt,
                run.CompletedAt,
                attachments.Count,
                transactions.Count
            ));
        }

        return TypedResults.Ok(new Paging<MonitoringRunDto>(result.Count, dtos));
    }

    private static async Task<Results<Ok<MonitoringRunDetailDto>, NotFound>> GetMonitoringRunById(
        Guid id,
        IMonitoringRepository repository,
        CancellationToken cancellationToken)
    {
        var run = await repository.GetMonitoringRunByIdAsync(id, cancellationToken);

        if (run == null)
        {
            return TypedResults.NotFound();
        }

        // Get counts
        var attachments = await repository.GetAttachmentsByMonitoringRunAsync(
            run.Id, 
            run.DatabaseId,
            new GridifyQuery { PageSize = 1 }, 
            cancellationToken);
        var transactions = await repository.GetTransactionsByMonitoringRunAsync(
            run.Id, 
            run.DatabaseId,
            new GridifyQuery { PageSize = 1 }, 
            cancellationToken);

        var dto = new MonitoringRunDetailDto(
            run.Id,
            run.DatabaseId,
            run.Database.Name,
            run.StartedAt,
            run.CompletedAt,
            attachments.Count,
            transactions.Count
        );

        return TypedResults.Ok(dto);
    }

    private static async Task<Results<Ok<Paging<AttachmentDto>>, NotFound>> GetAttachmentsByMonitoringRun(
        Guid id,
        [AsParameters] GridifyQuery query,
        IMonitoringRepository repository,
        CancellationToken cancellationToken)
    {
        // Check if monitoring run exists
        var run = await repository.GetMonitoringRunByIdAsync(id, cancellationToken);
        if (run == null)
        {
            return TypedResults.NotFound();
        }

        var result = await repository.GetAttachmentsByMonitoringRunAsync(id, run.DatabaseId, query, cancellationToken);

        var dtos = result.Data.Select(a => new AttachmentDto(
            a.Id,
            a.AttachmentId,
            a.ServerPid,
            a.State,
            a.AttachmentName,
            a.User,
            a.Role,
            a.RemoteProtocol,
            a.RemoteAddress,
            a.RemotePid,
            a.Timestamp,
            a.RemoteProcess,
            a.ClientVersion,
            a.RemoteVersion,
            a.RemoteHost,
            a.RemoteOsUser,
            a.AuthMethod,
            a.SystemFlag,
            a.IdleTimeout,
            a.IdleTimer,
            a.StatementTimeout,
            a.WireCompressed,
            a.WireEncrypted,
            a.WireCryptPlugin,
            a.SessionTimezone,
            a.Transactions?.Count ?? 0
        ));

        return TypedResults.Ok(new Paging<AttachmentDto>(result.Count, dtos));
    }

    private static async Task<Results<Ok<Paging<TransactionDto>>, NotFound>> GetTransactionsByMonitoringRun(
        Guid id,
        [AsParameters] GridifyQuery query,
        IMonitoringRepository repository,
        CancellationToken cancellationToken)
    {
        // Check if monitoring run exists
        var run = await repository.GetMonitoringRunByIdAsync(id, cancellationToken);
        if (run == null)
        {
            return TypedResults.NotFound();
        }

        var result = await repository.GetTransactionsByMonitoringRunAsync(id, run.DatabaseId, query, cancellationToken);

        var dtos = result.Data.Select(t => new TransactionDto(
            t.Id,
            t.TransactionId,
            t.AttachmentId,
            t.State,
            t.Timestamp,
            t.TopTransaction,
            t.OldestTransaction,
            t.OldestActive,
            t.IsolationMode,
            t.LockTimeout,
            t.ReadOnly,
            t.AutoCommit,
            t.AutoUndo,
            t.StatId
        ));

        return TypedResults.Ok(new Paging<TransactionDto>(result.Count, dtos));
    }
}
