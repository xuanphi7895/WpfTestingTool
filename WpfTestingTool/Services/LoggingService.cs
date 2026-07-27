using Microsoft.Extensions.Logging;

namespace WpfTestingTool.Services;

public class LoggingService
{
    private readonly ILogger<LoggingService> _logger;
    private readonly DatabaseService _database;

    public LoggingService(ILogger<LoggingService> logger, DatabaseService database)
    {
        _logger = logger;
        _database = database;
    }

    public async Task LogRequestAsync(HttpRequestDetails request, HttpResponseDetails response)
    {
        var logEntry = new LogEntry
        {
            Timestamp = DateTime.Now,
            Url = request.Url,
            Method = request.Method,
            StatusCode = response.StatusCode,
            ResponseTime = response.ResponseTime
        };

        await _database.SaveLogEntryAsync(logEntry);
        _logger.LogInformation("Request logged: {Method} {Url} - {StatusCode} ({ResponseTime}ms)",
            request.Method, request.Url, response.StatusCode, response.ResponseTime);
    }
}

public record LogEntry
{
    public int Id { get; init; }
    public DateTime Timestamp { get; init; }
    public string Url { get; init; } = string.Empty;
    public string Method { get; init; } = string.Empty;
    public int StatusCode { get; init; }
    public long ResponseTime { get; init; }
}