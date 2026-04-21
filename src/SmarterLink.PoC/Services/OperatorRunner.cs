using SmarterLink.Messaging;
using SmarterLink.PoC.Participants;

namespace SmarterLink.PoC.Services;

internal class OperatorRunner : BackgroundService
{
    private readonly Operator @operator;

    public OperatorRunner(Operator @operator)
    {
        this.@operator = @operator;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(1000);

        while (!stoppingToken.IsCancellationRequested)
        {
            await this.@operator.StepAsync();

            await Task.Delay(1000);
        }
    }
}