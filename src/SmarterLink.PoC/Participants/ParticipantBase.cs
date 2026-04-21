using SmarterLink.Core.Models;
using SmarterLink.Core.Protocol;
using SmarterLink.PoC.Styling;
using Spectre.Console;

namespace SmarterLink.PoC.Participants;

public abstract class ParticipantBase(ParticipantId id, IColoringStrategy coloringStrategy)
{
    public ParticipantId Id { get; } = id;

    public virtual Task StepAsync()
    {
        return Task.CompletedTask;
    }

    protected void Say(string message, string inflection = ">")
    {
        var participantMarkup = coloringStrategy.GetParticipantColorMarkup(this);
        AnsiConsole.MarkupLine($"[{participantMarkup}]{Id,18}[/] {inflection} {message}");
    }

    protected void SayPublishingProtocolData<TPayload>(string? message = null) where TPayload : ProtocolDataPayloadBase
    {
        var formattedMessage = string.IsNullOrWhiteSpace(message) ? string.Empty : $" -- {message}";
        var protocolDataMarkup = coloringStrategy.GetProtocolDataColorMarkup(typeof(TPayload));

        this.Say($"Publishing >> [{protocolDataMarkup}] [[ {typeof(TPayload).Name} ]] [/]{formattedMessage}", ">>");
    }

    protected void SayHandlingProtocolData(ProtocolDataPayloadBase protocolData, string? message = null)
    {
        var formattedMessage = string.IsNullOrWhiteSpace(message) ? string.Empty : $" -- {message}";
        var protocolDataMarkup = coloringStrategy.GetProtocolDataColorMarkup(protocolData.GetType());

        this.Say($"Handling << [{protocolDataMarkup}] [[ {protocolData.GetType().Name} ]] [/]{formattedMessage}", "<<");
    }
}
