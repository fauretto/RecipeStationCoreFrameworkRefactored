using System.Collections.ObjectModel;
using System.Windows.Input;
using Vision.App.Interfaces;
using Vision.App.Models;

namespace Vision.App.ViewModels;

public sealed class StationViewModel : ViewModelBase
{
    private readonly ISimulatorBridgeService _bridge;

    private StationStatus _status;
    private int _selectedRecipeType;
    private string _copySource = string.Empty;
    private string _copyDestination = string.Empty;
    private string _deleteName = string.Empty;
    private RecipeViewModel? _selectedRecipe;

    public string PcName       { get; }
    public string Name         { get; }
    public string RemoteIP     { get; }
    public int LocalRecvPort   { get; }
    public int LocalSendPort   { get; }
    public int RemoteRecvPort  { get; }
    public int RemoteSendPort  { get; }

    public ObservableCollection<RecipeViewModel> Recipes  { get; } = new();
    public ObservableCollection<LogEntry>        Log      { get; } = new();

    public StationStatus Status
    {
        get => _status;
        set { if (SetField(ref _status, value)) { OnPropertyChanged(nameof(IsOnline)); CommandManager.InvalidateRequerySuggested(); } }
    }

    public bool IsOnline => _status == StationStatus.Online;

    public int SelectedRecipeType
    {
        get => _selectedRecipeType;
        set => SetField(ref _selectedRecipeType, value);
    }

    public RecipeViewModel? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetField(ref _selectedRecipe, value) && value != null)
            {
                CopySource = value.Name;
                DeleteName = value.Name;
            }
        }
    }

    public string CopySource      { get => _copySource;      set => SetField(ref _copySource, value); }
    public string CopyDestination { get => _copyDestination; set => SetField(ref _copyDestination, value); }
    public string DeleteName      { get => _deleteName;      set => SetField(ref _deleteName, value); }

    public ICommand PingCommand            { get; }
    public ICommand RefreshRecipesCommand  { get; }
    public ICommand CopyRecipeCommand      { get; }
    public ICommand DeleteRecipeCommand    { get; }   // expects parameter = recipe name (string)

    public StationViewModel(RecipeStationConfig cfg, ISimulatorBridgeService bridge)
    {
        _bridge = bridge;
        PcName         = cfg.PcName;
        Name           = cfg.StationName;
        RemoteIP       = cfg.RemoteIP;
        LocalRecvPort  = cfg.LocalRecvPort;
        LocalSendPort  = cfg.LocalSendPort;
        RemoteRecvPort = cfg.RemoteRecvPort;
        RemoteSendPort = cfg.RemoteSendPort;
        _status        = bridge.GetStatus(cfg.StationName);

        PingCommand           = new RelayCommand(() => _bridge.Ping(Name), () => IsOnline);
        RefreshRecipesCommand = new RelayCommand(() => _bridge.RequestAllRecipes(Name, SelectedRecipeType), () => IsOnline);
        CopyRecipeCommand     = new RelayCommand(
            () => _bridge.CopyRecipe(Name, CopySource, CopyDestination),
            () => IsOnline && !string.IsNullOrWhiteSpace(CopySource) && !string.IsNullOrWhiteSpace(CopyDestination));
        DeleteRecipeCommand   = new RelayCommand(
            param =>
            {
                string? n = param as string ?? DeleteName;
                if (!string.IsNullOrWhiteSpace(n)) _bridge.DeleteRecipe(Name, n!);
            },
            param =>
            {
                string? n = param as string ?? DeleteName;
                return IsOnline && !string.IsNullOrWhiteSpace(n);
            });
    }

    public void ApplyAllRecipes(System.Collections.Generic.IReadOnlyList<Recipe> recipes, int recipeType)
    {
        if (recipeType != SelectedRecipeType) return;
        Recipes.Clear();
        foreach (var r in recipes) Recipes.Add(new RecipeViewModel(r));
    }
}
