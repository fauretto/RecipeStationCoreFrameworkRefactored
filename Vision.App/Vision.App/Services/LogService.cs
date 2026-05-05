using System;
using System.Collections.ObjectModel;
using Vision.App.Interfaces;
using Vision.App.Models;

namespace Vision.App.Services;

public sealed class LogService : ILogService
{
    public ObservableCollection<LogEntry> Entries { get; } = new();
    public int MaxEntries { get; }

    public LogService(int maxEntries = 1000)
    {
        if (maxEntries <= 0) throw new ArgumentOutOfRangeException(nameof(maxEntries));
        MaxEntries = maxEntries;
    }

    public void Add(string source, string message)
    {
        Entries.Add(new LogEntry(DateTime.Now, source, message));
        while (Entries.Count > MaxEntries) Entries.RemoveAt(0);
    }

    public void Clear() => Entries.Clear();
}
