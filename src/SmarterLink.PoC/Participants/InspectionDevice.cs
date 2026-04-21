using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SmarterLink.Clients;
using SmarterLink.Core.Models;
using SmarterLink.Core.Protocol.Events;
using SmarterLink.PoC.Styling;

namespace SmarterLink.PoC.Participants;

internal class InspectionDevice : ServiceParticipantBase
{
    private readonly DataProducerClient smarterLink;
    private readonly DataStoreApiClient dataStoreApi;
    private JobId? activeJobId;

    public InspectionDevice(DataProducerClient client, DataStoreApiClient dataStoreApi, IColoringStrategy coloringStrategy) : base("inspection-device", coloringStrategy)
    {
        this.smarterLink = client;
        this.dataStoreApi = dataStoreApi;
        this.smarterLink.Notifications.RegisterJobEventHandler<JobEvents.ActiveJobUpdated>(this.OnActiveJobUpdate);
    }

    private async Task OnActiveJobUpdate(JobEvents.ActiveJobUpdated message, string? userData)
    {
        this.SayHandlingProtocolData(message);
        this.activeJobId = message.JobId;
        
        var jobConfig = await this.dataStoreApi.DownloadJobConfigAsync(this.Id, message.JobId);
        this.Say($"Now configured for {message.JobId}.");
    }

    public async Task CaptureComponentImageAsync(ComponentId componentId, string imageId)
    {
        var fileId = imageId;

        var width = 150;
        var height = 50;
        var scale = 3;
        width *= scale;
        height *= scale;

        var image = new Image<Rgba32>(width, height);
        image.Mutate(ctx =>
        {
            var bg = Rgba32.ParseHex($"#{Random.Shared.Next(0x1000000):X6}");
            var bz = Rgba32.ParseHex($"#{Random.Shared.Next(0x1000000):X6}");
            var fg = Color.White;
            var shadow = Color.Black.WithAlpha(0.5f);

            ctx.BackgroundColor(bg);
            var shadowBrush = new SolidBrush(shadow);
            var foregrounBrush = new SolidBrush(fg);
            var font = SystemFonts.CreateFont("Arial", 12 * scale);

            var n = 5;
            ctx.DrawBeziers(bz, 1.5f, Enumerable.Range(0, (n * 3) + 1).Select(x => new PointF(Random.Shared.NextSingle() * width, Random.Shared.NextSingle() * height)).ToArray());

            ctx.DrawText(imageId, font, shadowBrush, new PointF(2 * scale, 2 * scale));
            ctx.DrawText(imageId, font, foregrounBrush, new PointF(2.5f * scale, 2.5f * scale));
        });

        byte[] buffer;
        using (var stream = new MemoryStream())
        {
            await image.SaveAsPngAsync(stream);
            stream.Position = 0;
            buffer = stream.ToArray();
        }

        this.Say($"Captured {imageId} for {componentId} and {this.activeJobId}.");
        var fileLocation = await this.dataStoreApi.UploadComponentImageAsync(this.Id, componentId, fileId, buffer);
        this.Say($"{imageId} sent to DataStore via API.");

        await this.smarterLink.NotifyInspectionEvent(
                this.Id,
                new InspectionEvents.ComponentImageAcquired(componentId, fileId, fileLocation, this.activeJobId!));
        this.SayPublishingProtocolData<InspectionEvents.ComponentImageAcquired>($" for Component {componentId}, Image {fileId}, Job {this.activeJobId}");
    }
}
