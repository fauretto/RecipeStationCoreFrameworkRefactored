using System;
using System.Collections.Generic;
using Vision.App.Models;

namespace Vision.App.Interfaces;

public interface ISimulatorBridgeService : IDisposable
{
    IReadOnlyList<string> StationNames { get; }
    StationStatus GetStatus(string stationName);

    event EventHandler<string>?                                          StationStatusChanged;       // station name
    event EventHandler<(string station, Recipe recipe)>?                 RecipeReceived;
    event EventHandler<(string station, IReadOnlyList<Recipe> recipes, int recipeType)>? AllRecipesReceived;
    event EventHandler<(string station, ushort seq)>?                    CommandFailed;
    event EventHandler<(string station, ushort seq)>?                    RecipeCopied;
    event EventHandler<(string station, ushort seq)>?                    RecipeDeleted;

    void ConnectAll();
    void DisconnectAll();
    void Ping(string stationName);
    void CopyRecipe(string stationName, string src, string dst);
    void DeleteRecipe(string stationName, string name);
    void RequestRecipeQuantity(string stationName, int recipeType = 0);
    void RequestRecipeName(string stationName, int index, int recipeType = 0);
    void RequestAllRecipes(string stationName, int recipeType = 0);
}
