using FirebirdAdmin.DTOs;
using FirebirdAdmin.Services.Collector;
using FirebirdAdmin.Services.Repositories;
using Gridify;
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

    private static async Task<IResult> TriggerCollection(
        [FromBody] CollectRequestDto? request,
        IMonitoringCollector monitoringCollector,
        CancellationToken cancellationToken)
    {
        Guid? databaseId = request?.DatabaseId;

        // Start collection asynchronously
        _ = Task.Run(async () =>
        {
            try
            {
                if (databaseId.HasValue)
                {
                    await monitoringCollector.CollectForDatabaseAsync(databaseId.Value, cancellationToken);
                }
                else
                {
                    await monitoringCollector.CollectAllAsync(cancellationToken);
                }
            }
            catch (Exception)
            {
                // Log error - in production, use proper logging
            }
        }, cancellationToken);

        // Return 202 Accepted with information on how to check status
        var response = new
        {
            Message = "Collection started",
            StatusEndpoint = databaseId.HasValue 
                ? $"/api/databases/{databaseId.Value}/monitoring-runs"
                : "/api/monitoring-runs"
        };

        return Results.Accepted("/api/monitoring/collect", response);
    }

    private static async Task<IResult> GetMonitoringRunsByDatabase(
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
            return Results.NotFound();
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

        return Results.Ok(new Paging<MonitoringRunDto>(result.Count, dtos));
    }

    private static async Task<IResult> GetMonitoringRunById(
        Guid id,
        IMonitoringRepository repository,
        CancellationToken cancellationToken)
    {
        var run = await repository.GetMonitoringRunByIdAsync(id, cancellationToken);

        if (run == null)
        {
            return Results.NotFound();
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

        return Results.Ok(dto);
    }

    private static async Task<IResult> GetAttachmentsByMonitoringRun(
        Guid id,
        [AsParameters] GridifyQuery query,
        IMonitoringRepository repository,
        CancellationToken cancellationToken)
    {
        // Check if monitoring run exists
        var run = await repository.GetMonitoringRunByIdAsync(id, cancellationToken);
        if (run == null)
        {
            return Results.NotFound();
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

        return Results.Ok(new Paging<AttachmentDto>(result.Count, dtos));
    }

    private static async Task<IResult> GetTransactionsByMonitoringRun(
        Guid id,
        [AsParameters] GridifyQuery query,
        IMonitoringRepository repository,
        CancellationToken cancellationToken)
    {
        // Check if monitoring run exists
        var run = await repository.GetMonitoringRunByIdAsync(id, cancellationToken);
        if (run == null)
        {
            return Results.NotFound();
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

        return Results.Ok(new Paging<TransactionDto>(result.Count, dtos));
    }
}
