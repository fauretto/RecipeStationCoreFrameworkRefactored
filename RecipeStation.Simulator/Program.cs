using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using RecipeStation.Simulator.Configuration;

namespace RecipeStation.Simulator;

internal static class Program
{
    static void Main(string[] args)
    {
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
            throw new FileNotFoundException("appsettings.json not found next to the executable.", path);

        var settings = JsonConvert.DeserializeObject<AppSettings>(File.ReadAllText(path))
            ?? throw new InvalidOperationException("Failed to parse appsettings.json");

        var pcConfigs = settings.PCs
            ?? throw new InvalidOperationException("No PCs found in appsettings.json");

        var simulators = pcConfigs
            .SelectMany(pc => pc.Stations.Select(s => new StationSimulator(s.ToRecipeStationConfig(pc.IP))))
            .ToList();

        Console.WriteLine($"Starting {simulators.Count} station simulator(s)...\n");
        simulators.ForEach(s => s.Start());

        Console.WriteLine("\nAll simulators running. Press Enter to stop.");
        Console.ReadLine();

        simulators.ForEach(s => s.Dispose());
        Console.WriteLine("Stopped.");
    }
}

internal sealed class AppSettings
{
    public List<PcConfig>? PCs { get; set; }
}
