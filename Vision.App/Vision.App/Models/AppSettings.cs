using System.Collections.Generic;
using System.Linq;

namespace Vision.App.Models;

public class AppSettings
{
    public List<PcConfig> PCs { get; set; } = [];

    public IEnumerable<RecipeStationConfig> AllStationConfigs()
        => PCs.SelectMany(pc => pc.Stations.Select(s => s.ToRecipeStationConfig(pc.PcName, pc.IP)));
}
