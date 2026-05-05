using System.Windows;
using System.Windows.Controls;
using Vision.App.ViewModels;

namespace Vision.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is MainViewModel vm && e.NewValue is StationViewModel st)
            vm.SelectedStation = st;
    }
}
