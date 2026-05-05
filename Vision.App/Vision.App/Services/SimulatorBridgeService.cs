using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using Vision.App.Interfaces;
using Vision.App.Models;

namespace Vision.App.Services;

/// <summary>
/// High-level facade that wraps the station hub and exposes recipe-oriented operations
/// to the ViewModels. All events are marshalled onto the UI dispatcher.
/// </summary>
public sealed class SimulatorBridgeService : ISimulatorBridgeService
{
    private readonly IRecipeStationHub _hub;
    private readonly ILogService _log;
    private readonly Dispatcher _dispatcher;
    private readonly Dictionary<string, StationStatus> _statuses = new();
    private bool _disposed;

    public IReadOnlyList<string> StationNames { get; }

    public event EventHandler<string>?                                          StationStatusChanged;
    public event EventHandler<(string station, Recipe recipe)>?                 RecipeReceived;
    public event EventHandler<(string station, IReadOnlyList<Recipe> recipes, int recipeType)>? AllRecipesReceived;
    public event EventHandler<(string station, ushort seq)>?                    CommandFailed;
    public event EventHandler<(string station, ushort seq)>?                    RecipeCopied;
    public event EventHandler<(string station, ushort seq)>?                    RecipeDeleted;

    public SimulatorBridgeService(IRecipeStationHub hub, ILogService log, Dispatcher dispatcher)
    {
        _hub        = hub;
        _log        = log;
        _dispatcher = dispatcher;
        StationNames = _hub.StationNames.ToList().AsReadOnly();

        foreach (var name in StationNames)
            _statuses[name] = StationStatus.Offline;

        foreach (var client in _hub.Clients)
            Wire(client);
    }

    public StationStatus GetStatus(string stationName)
        => _statuses.TryGetValue(stationName, out var s) ? s : StationStatus.Offline;

    public void ConnectAll()
    {
        foreach (var name in StationNames) SetStatus(name, StationStatus.Connecting);
        _hub.GoOnlineAll();
        foreach (var name in StationNames) SetStatus(name, StationStatus.Online);
    }

    public void DisconnectAll()
    {
        _hub.GoOfflineAll();
        foreach (var name in StationNames) SetStatus(name, StationStatus.Offline);
    }

    public void Ping(string stationName)
        => Invoke(stationName, c => c.SendPing());

    public void CopyRecipe(string stationName, string src, string dst)
        => Invoke(stationName, c => c.SendCopyRecipe(src, dst));

    public void DeleteRecipe(string stationName, string name)
        => Invoke(stationName, c => c.SendDeleteRecipe(name));

    public void RequestRecipeQuantity(string stationName, int recipeType = 0)
        => Invoke(stationName, c => c.SendGetRecipeQuantity(recipeType));

    public void RequestRecipeName(string stationName, int index, int recipeType = 0)
        => Invoke(stationName, c => c.SendGetRecipeName(index, recipeType));

    public void RequestAllRecipes(string stationName, int recipeType = 0)
        => Invoke(stationName, c => c.SendGetAllRecipeNames(recipeType));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _hub.Dispose(); } catch { }
    }

    // ── internals ────────────────────────────────────────────────────────────

    private void Wire(IRecipeStationClient client)
    {
        var name = client.StationName;

        client.LogMessage += (_, msg) => OnUi(() => _log.Add(name, msg));

        client.RecipeCopiedReceived += (_, seq) => OnUi(() =>
        {
            _log.Add(name, $"Recipe copied SEQ:{seq:X4}");
            RecipeCopied?.Invoke(this, (name, seq));
        });

        client.RecipeDeletedReceived += (_, seq) => OnUi(() =>
        {
            _log.Add(name, $"Recipe deleted SEQ:{seq:X4}");
            RecipeDeleted?.Invoke(this, (name, seq));
        });

        client.RecipeQuantityReceived += (_, e) => OnUi(() =>
            _log.Add(name, $"Recipe qty: {e.quantity} (type:{e.recipeType})"));

        client.RecipeNameReceived += (_, e) => OnUi(() =>
        {
            _log.Add(name, $"Recipe [{e.index}]: \"{e.name}\" (type:{e.recipeType})");
            RecipeReceived?.Invoke(this, (name,
                new Recipe { Index = e.index, Name = e.name, RecipeType = e.recipeType }));
        });

        client.AllRecipeNamesReceived += (_, e) => OnUi(() =>
        {
            _log.Add(name, $"All recipes (type:{e.recipeType}, count:{e.names.Count})");
            var recipes = new List<Recipe>(e.names.Count);
            for (int i = 0; i < e.names.Count; i++)
                recipes.Add(new Recipe { Index = i, Name = e.names[i], RecipeType = e.recipeType });
            AllRecipesReceived?.Invoke(this, (name, recipes.AsReadOnly(), e.recipeType));
        });

        client.CommandFailedReceived += (_, seq) => OnUi(() =>
        {
            _log.Add(name, $"Command failed SEQ:{seq:X4}");
            SetStatus(name, StationStatus.Error);
            CommandFailed?.Invoke(this, (name, seq));
        });
    }

    private void Invoke(string stationName, Action<IRecipeStationClient> action)
    {
        if (!_hub.StationNames.Contains(stationName)) return;
        try { action(_hub[stationName]); }
        catch (Exception ex) { _log.Add(stationName, $"Command error: {ex.Message}"); }
    }

    private void SetStatus(string stationName, StationStatus status)
    {
        OnUi(() =>
        {
            _statuses[stationName] = status;
            StationStatusChanged?.Invoke(this, stationName);
        });
    }

    private void OnUi(Action a)
    {
        if (_dispatcher.CheckAccess()) a();
        else _dispatcher.BeginInvoke(a);
    }
}
