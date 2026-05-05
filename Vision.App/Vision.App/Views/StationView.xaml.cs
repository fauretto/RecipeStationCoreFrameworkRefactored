using System.Windows;
using System.Windows.Controls;
using Vision.App.ViewModels;

namespace Vision.App.Views;

public partial class StationView : UserControl
{
    public StationView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Code-behind handles the confirmation MessageBox; the ViewModel only knows about the command.
    /// </summary>
    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StationViewModel vm) return;

        string name = DeleteNameBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Recipe name cannot be empty.", "Delete recipe",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"Delete recipe \"{name}\" on station \"{vm.Name}\"?\nThis cannot be undone.",
            "Confirm delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (result == MessageBoxResult.Yes && vm.DeleteRecipeCommand.CanExecute(name))
            vm.DeleteRecipeCommand.Execute(name);
    }
}
