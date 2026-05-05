using System;
using System.IO;
using System.Windows;
using Vision.App.Interfaces;
using Vision.App.Models;
using Vision.App.Repositories;
using Vision.App.Services;
using Vision.App.Services.Stations;
using Vision.App.ViewModels;
using Vision.App.Views;

namespace Vision.App;

public partial class App : Application
{
    private ISimulatorBridgeService? _bridge;
    private ILogService? _logService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            string settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

            IAppSettingsRepository repo = new JsonAppSettingsRepository(settingsPath);
            AppSettings settings = repo.Load();

            _logService = new LogService(maxEntries: 1000);

            IRecipeStationHub hub = new RecipeStationHub(settings.AllStationConfigs());
            _bridge = new SimulatorBridgeService(hub, _logService, Dispatcher);

            MainViewModel mainVm = new(_bridge, _logService, settings);

            MainWindow window = new() { DataContext = mainVm };
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to start Vision.App:\n\n{ex.Message}",
                "Vision.App – Startup error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _bridge?.Dispose(); } catch { }
        base.OnExit(e);
    }
}
