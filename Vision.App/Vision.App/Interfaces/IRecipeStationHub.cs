using System;
using System.Collections.Generic;

namespace Vision.App.Interfaces;

public interface IRecipeStationHub : IDisposable
{
    IRecipeStationClient this[string name] { get; }
    IReadOnlyCollection<IRecipeStationClient> Clients { get; }
    IReadOnlyCollection<string> StationNames { get; }

    void GoOnlineAll();
    void GoOfflineAll();
}
