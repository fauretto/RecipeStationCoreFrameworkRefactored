using Vision.App.Models;

namespace Vision.App.ViewModels;

public class RecipeViewModel : ViewModelBase
{
    public int    Index      { get; }
    public string Name       { get; }
    public int    RecipeType { get; }

    public RecipeViewModel(Recipe recipe)
    {
        Index      = recipe.Index;
        Name       = recipe.Name;
        RecipeType = recipe.RecipeType;
    }
}
