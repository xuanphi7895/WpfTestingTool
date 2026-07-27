using System.IO;
using System.Text.Json;

namespace WpfTestingTool.Services;

public class ExportService
{
    public async Task ExportToJsonAsync(object data, string filePath)
    {
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task ExportToCsvAsync(IEnumerable<LogEntry> logs, string filePath)
    {
        var lines = new List<string>
        {
            "Timestamp,Method,Url,StatusCode,ResponseTime"
        };

        lines.AddRange(logs.Select(log =>
            $"{log.Timestamp:yyyy-MM-dd HH:mm:ss},{log.Method},{log.Url},{log.StatusCode},{log.ResponseTime}"));

        await File.WriteAllLinesAsync(filePath, lines);
    }
}