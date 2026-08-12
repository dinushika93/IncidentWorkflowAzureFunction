using System.Text.Json.Serialization;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Function_Incident_Agent_Workflow;

public sealed class IncidentIngestionTrigger
{
    private readonly QueueClient _queueClient;
    private readonly ILogger<IncidentIngestionTrigger> _logger;

    public IncidentIngestionTrigger(
        IConfiguration configuration,
        ILogger<IncidentIngestionTrigger> logger)
    {
        _logger = logger;

        var connectionString = configuration["INCIDENT_STORAGE_CONNECTION"]
            ?? throw new InvalidOperationException("INCIDENT_STORAGE_CONNECTION is not configured.");
        var queueName = configuration["QUEUE_NAME"] ?? "incident-queue";

        _queueClient = new QueueClient(connectionString, queueName);
    }

    [Function(nameof(IncidentIngestionTrigger))]
    public async Task Run(
        [BlobTrigger("%BLOB_CONTAINER_NAME%/{name}", Connection = "INCIDENT_STORAGE_CONNECTION")]
        Stream blobStream,
        string name,
        CancellationToken cancellationToken)
    {
        if (!name.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogDebug("Ignoring non-log artifact {ArtifactPath}.", name);
            return;
        }

        var incidentId = $"incident_{Guid.NewGuid():N}";
        var message = new IncidentMessage(incidentId, name);

        try
        {
            await blobStream.CopyToAsync(Stream.Null, cancellationToken);
            await _queueClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
            await _queueClient.SendMessageAsync(
                BinaryData.FromObjectAsJson(message).ToString(),
                cancellationToken);

            _logger.LogInformation(
                "Queued incident {IncidentId} for artifact {ArtifactPath}.",
                incidentId,
                name);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Processing was cancelled for artifact {ArtifactPath}.", name);
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to ingest artifact {ArtifactPath} as incident {IncidentId}.",
                name,
                incidentId);
            throw;
        }
    }

    private sealed record IncidentMessage(
        [property: JsonPropertyName("incident_id")] string IncidentId,
        [property: JsonPropertyName("artifact_path")] string ArtifactPath);
}