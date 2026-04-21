using SmarterLink.Clients;
using SmarterLink.Core.Protocol.Events;
using SmarterLink.PoC.Styling;
using System.Collections.Concurrent;

namespace SmarterLink.PoC.Participants;

internal class ImageClassifierA : ServiceParticipantBase
{
    private readonly DataProcessorClient smarterLink;
    private readonly DataStoreApiClient dataStoreApi;
    private readonly ConcurrentQueue<InspectionEvents.ComponentImageAcquired> queue = new();

    public ImageClassifierA(DataProcessorClient client, DataStoreApiClient dataStoreApi, IColoringStrategy coloringStrategy) : base("img-classifier-A", coloringStrategy)
    {
        this.smarterLink = client;
        this.dataStoreApi = dataStoreApi;

        this.smarterLink.Notifications.RegisterInspectionEventHandler<InspectionEvents.ComponentImageAcquired>(this.OnNewComponentImage);
    }

    private Task OnNewComponentImage(InspectionEvents.ComponentImageAcquired payload, string? userData)
    {
        this.queue.Enqueue(payload);

        return Task.CompletedTask;
    }

    public override async Task StepAsync()
    {
        if (this.queue.TryDequeue(out var item))
        {
            this.SayHandlingProtocolData(item);

            var jobConfig = await this.dataStoreApi.DownloadJobConfigAsync(this.Id, item.JobId);
            var imageFile = await this.dataStoreApi.DownloadComponentImageAsync(this.Id, item.ComponentId, item.FileId);

            var timeRemaining = Random.Shared.Next(2, 6);
            while (timeRemaining > 0)
            {
                this.Say($"  {timeRemaining} second(s) remaining...");

                await Task.Delay(1000);
                timeRemaining--;
            }

            var analysisFileId = Path.GetFileNameWithoutExtension(item.FileId) + ".anA";

            this.Say($"Finished processing {item.FileId}.  Generated {analysisFileId}.");
            
            var buffer = new byte[100];
            Random.Shared.NextBytes(buffer);

            var fileLocation = await this.dataStoreApi.UploadComponentAnalysisAsync(this.Id, item.ComponentId, analysisFileId, buffer);

            await this.smarterLink.NotifyDataProcessorEvent(
                this.Id,
                new DataProcessorEvents.ComponentAnalysisUpdated(item.ComponentId, analysisFileId, fileLocation, item.JobId!));
            this.SayPublishingProtocolData<DataProcessorEvents.ComponentAnalysisUpdated>($" for Component {item.ComponentId}, Analysis {analysisFileId}, Job {item.JobId}");
        }
    }
}
