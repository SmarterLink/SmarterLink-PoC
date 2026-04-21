using SmarterLink.Clients;
using SmarterLink.Core.Models;
using SmarterLink.Core.Protocol.Events;
using SmarterLink.PoC.Styling;
using Spectre.Console;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmarterLink.PoC.Participants;

internal class HumanMachineInterface : ServiceParticipantBase
{
    private readonly HmiClient smarterLink;
    private readonly DataStoreApiClient dataStoreApi;

    public HumanMachineInterface(HmiClient hmiClient, DataStoreApiClient dataStoreApi, IColoringStrategy coloringStrategy) : base("hmi", coloringStrategy)
    {
        this.smarterLink = hmiClient;
        this.dataStoreApi = dataStoreApi;
        this.smarterLink.Notifications.RegisterDataProcessorEventHandler<DataProcessorEvents.ComponentReportUpdated>(this.OnNewComponentReport);
    }

    internal async Task SetActiveJob(JobId jobId)
    {
        this.Say($"Setting Active job set to {jobId}");

        var config = new JobConfig();
        config["img-classifier-A"] = JsonSerializer.SerializeToNode<object>(new
        {
            StuffA = 1,
            StuffB = 2,
        })!;
        config["img-classifier-B"] = JsonSerializer.SerializeToNode<object>(new
        {
            StuffY = 88.88,
            StuffZ = 99.99,
        })!;

        var  options = new JsonSerializerOptions()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        var buffer = JsonSerializer.SerializeToUtf8Bytes(config, options);
        await this.dataStoreApi.UploadJobConfigAsync(this.Id, jobId, buffer);

        this.SayPublishingProtocolData<JobEvents.ActiveJobUpdated>();
        await this.smarterLink.NotifyJobEvent(this.Id, new JobEvents.ActiveJobUpdated(jobId));
    }

    private async Task OnNewComponentReport(DataProcessorEvents.ComponentReportUpdated payload, string? userData)
    {
        var reportFile = await this.dataStoreApi.DownloadComponentReportAsync(this.Id, payload.ComponentId, payload.FileId);

        this.SayHandlingProtocolData(payload, $"Displaying (fake) report to user:");

        // Create a table
        var table = new Table();

        // Add some columns
        table.AddColumn(payload.ComponentId.Value);
        table.AddColumn(new TableColumn(payload.FileId).Centered());

        // Add some rows
        table.AddRow("Baz", "[green]Qux[/]");
        table.AddRow(new Markup("[blue]Corgi[/]"), new Panel("Waldo"));

        // Render the table to the console
        AnsiConsole.Write(table);
    }
}
