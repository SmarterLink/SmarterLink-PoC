using SmarterLink.Core.Protocol;
using SmarterLink.Core.Protocol.Events;
using SmarterLink.PoC.Participants;

namespace SmarterLink.PoC.Styling;

internal class BasicColoringStrategy : IColoringStrategy
{
    public string GetParticipantColorMarkup(ParticipantBase participant)
    {
        return "bold white on default";
    }

    public string GetProtocolDataColorMarkup(Type protocolDataType)
    {
        return protocolDataType switch
        {
            Type t when t == typeof(JobEvents.ActiveJobUpdated) => "black on gold1",
            Type t when t == typeof(InspectionEvents.ComponentImageAcquired) => "gold1 on navyblue",
            Type t when t == typeof(DataProcessorEvents.ComponentAnalysisUpdated) => "gold1 on deepskyblue4_2",
            Type t when t == typeof(DataProcessorEvents.ComponentReportUpdated) => "gold1 on royalblue1",
            _ => "grey50 on grey11"
        };
    }
}
