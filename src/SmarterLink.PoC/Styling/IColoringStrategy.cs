using SmarterLink.Core.Protocol;
using SmarterLink.PoC.Participants;

namespace SmarterLink.PoC.Styling;

public interface IColoringStrategy
{
    string GetParticipantColorMarkup(ParticipantBase participant);
    string GetProtocolDataColorMarkup(Type protocolDataType);
}