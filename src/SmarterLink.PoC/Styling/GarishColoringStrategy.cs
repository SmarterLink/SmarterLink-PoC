using SmarterLink.PoC.Participants;

namespace SmarterLink.PoC.Styling;
internal class GarishColoringStrategy : IColoringStrategy
{
    private readonly BasicColoringStrategy basic;

    public GarishColoringStrategy()
    {
        this.basic = new BasicColoringStrategy();
    }

    public string GetParticipantColorMarkup(ParticipantBase participant)
    {
        var result = participant switch
        {
            Operator => "bold black on white",
            HumanMachineInterface => "olive on grey11",
            InspectionDevice => "grey0 on grey",
            DataStore => "bold yellow on purple",
            ImageClassifierA => "yellow on maroon",
            ImageClassifierB => "yellow on darkblue",
            ReportGenerator => "yellow on darkgreen",
            AuditTrailLogger => "silver on grey11",
            _ => "default on default"
        };

        return result;
    }

    public string GetProtocolDataColorMarkup(Type protocolDataType) => this.basic.GetProtocolDataColorMarkup(protocolDataType);
}
