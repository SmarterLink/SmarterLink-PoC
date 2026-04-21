using SmarterLink.Clients;
using SmarterLink.Core.Protocol;
using SmarterLink.PoC.Styling;
using Spectre.Console;

namespace SmarterLink.PoC.Participants;

internal class AuditTrailLogger : ServiceParticipantBase
{
    private readonly NotificationClient smarterLink;

    public AuditTrailLogger(NotificationClient client, IColoringStrategy coloringStrategy) : base("audit-trail-logger", coloringStrategy)
    {
        this.smarterLink = client;

        this.smarterLink.RegisterCatchAllStandardEventHandler(this.HandleNotification);
        this.smarterLink.RegisterCustomPayloadHandler("smarter-link/#", this.CustomPayloadHandler);
    }

    private Task HandleNotification(ProtocolDataPayloadBase message, string? userData)
    {
        this.SayHandlingProtocolData(message, message.ToString());
        
        return Task.CompletedTask;
    }

    private Task CustomPayloadHandler(string topic, ProtocolDataHeader header, string customPayload)
    {
        this.Say($"Received Custom Payload of type {header.PayloadType} on Topic {topic}");
        this.Say($"  Custom Payload: \r\n{customPayload.EscapeMarkup()}");

        return Task.CompletedTask;
    }
}
