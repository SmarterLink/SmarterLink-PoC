using SmarterLink.Core.Models;
using SmarterLink.PoC.Styling;

namespace SmarterLink.PoC.Participants;

public abstract class ServiceParticipantBase(ParticipantId id, IColoringStrategy coloringStrategy) : ParticipantBase(id, coloringStrategy)
{
    public void Start() => this.Say("Started");

    public void Stop() => this.Say("Stopped");
}
