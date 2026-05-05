using System.Collections.Generic;

namespace Vision.App.Models;

public class PcConfig
{
    public string PcName { get; set; } = string.Empty;
    public string IP     { get; set; } = string.Empty;
    public List<StationPortConfig> Stations { get; set; } = [];
}
