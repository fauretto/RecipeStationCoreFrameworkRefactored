using System.Collections.ObjectModel;

namespace Vision.App.ViewModels;

public sealed class PcGroupViewModel : ViewModelBase
{
    public string PcName { get; }
    public string IP     { get; }
    public ObservableCollection<StationViewModel> Stations { get; } = new();

    public PcGroupViewModel(string pcName, string ip)
    {
        PcName = pcName;
        IP     = ip;
    }
}
