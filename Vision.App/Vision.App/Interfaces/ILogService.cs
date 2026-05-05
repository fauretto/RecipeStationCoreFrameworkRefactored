using System.Collections.ObjectModel;
using Vision.App.Models;

namespace Vision.App.Interfaces;

public interface ILogService
{
    ObservableCollection<LogEntry> Entries { get; }
    int MaxEntries { get; }

    void Add(string source, string message);
    void Clear();
}
