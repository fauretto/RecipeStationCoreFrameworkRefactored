using System;

namespace Vision.App.Models;

public class LogEntry
{
    public DateTime Timestamp { get; }
    public string   Source    { get; }
    public string   Message   { get; }

    public LogEntry(DateTime timestamp, string source, string message)
    {
        Timestamp = timestamp;
        Source    = source;
        Message   = message;
    }

    public override string ToString()
        => $"[{Timestamp:HH:mm:ss.fff}] {Source}: {Message}";
}
