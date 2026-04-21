using SmarterLink.Messaging;
using SmarterLink.PoC.Styling;

namespace SmarterLink.PoC.Participants;

internal class Operator : ParticipantBase
{
    private readonly Queue<Func<Task>> actions = new();
    private readonly HumanMachineInterface hid;
    private readonly InspectionDevice inspectionDevice;

    public Operator(HumanMachineInterface hid, InspectionDevice inspectionDevice, IColoringStrategy coloringStrategy) : base("(( Operator ))", coloringStrategy)
    {
        this.hid = hid;
        this.inspectionDevice = inspectionDevice;

        //this.actions.Enqueue(this.NoOp);
        //this.actions.Enqueue(this.PressAnyKeyToContinue);
        this.actions.Enqueue(this.SetActiveJob);
        //this.actions.Enqueue(this.NoOp);
        this.actions.Enqueue(this.InspectPart);
        //this.actions.Enqueue(this.NoOp);
        this.actions.Enqueue(this.InspectPart);
        //this.actions.Enqueue(this.NoOp);
        this.actions.Enqueue(this.InspectPart);
    }

    private Task PressAnyKeyToContinue(string message = "Press any key to continue...")
    {
        this.Say(message);
        Console.ReadKey(true);

        return Task.CompletedTask;
    }

    private Task NoOp() => Task.CompletedTask;

    private Task SetActiveJob()
    {
        var jobId = $"Job-{Random.Shared.Next(999)}";
        this.Say($"Setting active job to {jobId}");
        
        return this.hid.SetActiveJob(jobId);
    }

    private async Task InspectPart()
    {
        var partNumber = $"{Random.Shared.Next(99):000}";
        var componentId = $"Comp-{partNumber}";
        this.Say($"Inspecting {componentId}");

        var imageCount = Random.Shared.Next(2, 5);

        await Task.Delay(250);
        for (var i = 0; i < imageCount; i++)
        {
            await Task.Delay(1000);

            if (i > 0)
            {
                await this.PressAnyKeyToContinue(message: "Press any key to capture next image...");
            }

            var imageId = $"Comp-{partNumber}-{i + 1:00}.png";
            this.Say($"Capturing image {imageId} for {componentId}");
            
            await this.inspectionDevice.CaptureComponentImageAsync(componentId, imageId);
        }
    }

    public override async Task StepAsync()
    {
        if (this.actions.TryDequeue(out var action))
        {
            await PressAnyKeyToContinue();
            await action();
        }
    }
}
