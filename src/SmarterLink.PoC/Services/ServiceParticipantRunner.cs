using SmarterLink.PoC.Participants;

namespace SmarterLink.PoC.Services;

internal class ServiceParticipantRunner : BackgroundService
{
    private readonly List<ServiceParticipantBase> participants;

    public ServiceParticipantRunner(IEnumerable<ServiceParticipantBase> participants)
    {
        this.participants = participants.ToList();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(1000);

        foreach (var participant in this.participants)
        {
            participant.Start();
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.WhenAll(this.participants.Select(p => p.StepAsync()));
            await Task.Delay(1000);
        }

        foreach (var participant in this.participants)
        {
            participant.Stop();
        }
    }
}