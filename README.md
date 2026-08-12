# Incident ingestion function

This .NET 8 isolated Azure Function watches the `artifacts` blob container. `.log` uploads are converted into JSON messages and sent to the `incident-queue` Azure Storage queue.

## Configuration

- `AzureWebJobsStorage`: Storage connection string used by the blob trigger and queue client.
- `CONTAINER_NAME`: Source container; defaults to `artifacts` in the sample settings.
- `QUEUE_NAME`: Destination queue; defaults to `incident-queue`.

The message schema is:

```json
{
  "incident_id": "incident_<guid>",
  "artifact_path": "logs/example.log"
}
```

## Run locally

1. Start Azurite with Blob and Queue services enabled.
2. Create an `artifacts` container and upload a file ending in `.log`.
3. Start the project with `func start` or the VS Code launch profile.
4. Inspect `incident-queue` using Storage Explorer.

`local.settings.json` uses `UseDevelopmentStorage=true`; do not commit production connection strings.

## Deploy with Bicep

Deploy `infra/main.bicep` with globally unique values for `functionAppName` and `storageAccountName`, then publish with `func azure functionapp publish <functionAppName>`. The template creates the storage account, containers, queue, Application Insights, Linux Consumption plan, and Function App settings.