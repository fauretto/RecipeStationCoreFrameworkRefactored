using System;
using System.IO;
using Newtonsoft.Json;
using Vision.App.Interfaces;
using Vision.App.Models;

namespace Vision.App.Repositories;

public sealed class JsonAppSettingsRepository : IAppSettingsRepository
{
    private readonly string _path;

    public JsonAppSettingsRepository(string path) => _path = path;

    public AppSettings Load()
    {
        if (!File.Exists(_path))
            throw new FileNotFoundException("appsettings.json not found.", _path);

        var settings = JsonConvert.DeserializeObject<AppSettings>(File.ReadAllText(_path))
            ?? throw new InvalidOperationException("Failed to parse appsettings.json");

        if (settings.PCs == null || settings.PCs.Count == 0)
            throw new InvalidOperationException("No PCs found in appsettings.json");

        return settings;
    }
}
