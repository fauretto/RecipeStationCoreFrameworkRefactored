using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows.Input;
using Vision.App.Interfaces;
using Vision.App.Models;

namespace Vision.App.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly ISimulatorBridgeService _bridge;
    private readonly ILogService _log;
    private StationViewModel? _selectedStation;

    public ObservableCollection<PcGroupViewModel>  Pcs     { get; } = new();
    public ObservableCollection<StationViewModel>  Stations { get; } = new();
    public ObservableCollection<LogEntry>          GlobalLog => _log.Entries;

    public StationViewModel? SelectedStation
    {
        get => _selectedStation;
        set => SetField(ref _selectedStation, value);
    }

    public int OnlineCount  => Stations.Count(s => s.IsOnline);
    public int TotalCount   => Stations.Count;

    public ICommand ConnectAllCommand    { get; }
    public ICommand DisconnectAllCommand { get; }
    public ICommand ClearGlobalLogCommand { get; }

    public MainViewModel(ISimulatorBridgeService bridge, ILogService log, AppSettings settings)
    {
        _bridge = bridge;
        _log    = log;

        foreach (var pc in settings.PCs)
        {
            var group = new PcGroupViewModel(pc.PcName, pc.IP);
            foreach (var station in pc.Stations)
            {
                var cfg = station.ToRecipeStationConfig(pc.PcName, pc.IP);
                var vm  = new StationViewModel(cfg, _bridge);
                group.Stations.Add(vm);
                Stations.Add(vm);
            }
            Pcs.Add(group);
        }

        if (Stations.Count > 0) SelectedStation = Stations[0];

        ConnectAllCommand     = new RelayCommand(() => _bridge.ConnectAll(),    () => Stations.Any(s => !s.IsOnline));
        DisconnectAllCommand  = new RelayCommand(() => _bridge.DisconnectAll(), () => Stations.Any(s =>  s.IsOnline));
        ClearGlobalLogCommand = new RelayCommand(() => _log.Clear());

        _bridge.StationStatusChanged += (_, name) =>
        {
            var st = Stations.FirstOrDefault(x => x.Name == name);
            if (st != null) st.Status = _bridge.GetStatus(name);
            OnPropertyChanged(nameof(OnlineCount));
        };

        _bridge.AllRecipesReceived += (_, e) =>
        {
            var st = Stations.FirstOrDefault(x => x.Name == e.station);
            st?.ApplyAllRecipes(e.recipes, e.recipeType);
        };

        // Forward newly-added global log entries to the matching station's per-station log.
        _log.Entries.CollectionChanged += (_, ev) =>
        {
            if (ev.Action != NotifyCollectionChangedAction.Add || ev.NewItems == null) return;
            foreach (LogEntry entry in ev.NewItems)
            {
                var st = Stations.FirstOrDefault(x => x.Name == entry.Source);
                if (st == null) continue;
                st.Log.Add(entry);
                while (st.Log.Count > _log.MaxEntries) st.Log.RemoveAt(0);
            }
        };
    }
}
