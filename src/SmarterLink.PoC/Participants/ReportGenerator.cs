using SmarterLink.Clients;
using SmarterLink.Core.Models;
using SmarterLink.Core.Protocol.Events;
using SmarterLink.PoC.Styling;
using System.Collections.Concurrent;

namespace SmarterLink.PoC.Participants;

internal class ReportGenerator : ServiceParticipantBase
{
    private readonly DataProcessorClient smarterLink;
    private readonly DataStoreApiClient dataStoreApi;
    private readonly ConcurrentQueue<DataProcessorEvents.ComponentAnalysisUpdated> queue = new();
    private readonly Dictionary<ComponentId, int> analysisCountByGroupId = new();

    public ReportGenerator(DataProcessorClient client, DataStoreApiClient dataStoreApi, IColoringStrategy coloringStrategy) : base("report-generator", coloringStrategy)
    {
        this.smarterLink = client;
        this.dataStoreApi = dataStoreApi;
        this.smarterLink.Notifications.RegisterDataProcessorEventHandler<DataProcessorEvents.ComponentAnalysisUpdated>(this.OnNewComponentAnalysis);
    }

    private Task OnNewComponentAnalysis(DataProcessorEvents.ComponentAnalysisUpdated payload, string? userData)
    {
        this.queue.Enqueue(payload);

        return Task.CompletedTask;
    }

    public override async Task StepAsync()
    {
        if (this.queue.TryDequeue(out var item))
        {
            this.SayHandlingProtocolData(item);
            var analysisFile = await this.dataStoreApi.DownloadComponentAnalysisAsync(this.Id, item.ComponentId, item.FileId);

            var groupId = Path.GetFileNameWithoutExtension(item.FileId);

            var analysisCount = this.analysisCountByGroupId.GetValueOrDefault(groupId);
            this.analysisCountByGroupId[groupId] = ++analysisCount;

            var threshold = 2;
            if (analysisCount < threshold)
            {
                var remaining = threshold - analysisCount;
                this.Say($"Received analysis result for {groupId}, however {remaining} more {(remaining == 1 ? "is" : "are")} needed to produce a report.");
            }
            else
            {
                var reportFileId = Path.GetFileNameWithoutExtension(item.FileId) + ".report";

                this.Say($"Finished processing {groupId}.  Generated Report {reportFileId}.");

                var buffer = new byte[100];
                Random.Shared.NextBytes(buffer);

                var fileLocation = await this.dataStoreApi.UploadComponentReportAsync(this.Id, item.ComponentId, reportFileId, buffer);

                await this.smarterLink.NotifyDataProcessorEvent(
                    this.Id,
                    new DataProcessorEvents.ComponentReportUpdated(item.ComponentId, reportFileId, fileLocation, item.JobId));
                this.SayPublishingProtocolData<DataProcessorEvents.ComponentReportUpdated>($" for Component {item.ComponentId}, Report {reportFileId}, Job {item.JobId}");
            }
        }
    }
}
