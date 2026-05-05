namespace Vision.App.Models;

public class StationPortConfig
{
    public string StationName   { get; set; } = string.Empty;
    public int LocalRecvPort    { get; set; }
    public int LocalSendPort    { get; set; }
    public int RemoteRecvPort   { get; set; }
    public int RemoteSendPort   { get; set; }

    public RecipeStationConfig ToRecipeStationConfig(string pcName, string ip) => new()
    {
        StationName    = StationName,
        PcName         = pcName,
        RemoteIP       = ip,
        LocalRecvPort  = LocalRecvPort,
        LocalSendPort  = LocalSendPort,
        RemoteRecvPort = RemoteRecvPort,
        RemoteSendPort = RemoteSendPort,
    };
}
