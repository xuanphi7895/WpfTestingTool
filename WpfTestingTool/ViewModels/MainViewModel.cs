//using System.Collections.ObjectModel;
//using System.Windows.Input;
//using WpfTestingTool.Services;

//namespace WpfTestingTool.ViewModels;

//public class MainViewModel : ViewModelBase
//{
//    private readonly HttpClientService _httpClient;
//    private readonly BenchmarkService _benchmark;
//    private readonly MemoryProfiler _memoryProfiler;
//    private readonly LoggingService _logging;
//    private readonly DatabaseService _database;

//    private string _url = "https://api.example.com";
//    private string _method = "GET";
//    private string _requestBody = string.Empty;
//    private string _responseBody = string.Empty;
//    private int _statusCode;
//    private long _responseTime;
//    private bool _isLoading;

//    public MainViewModel(
//        HttpClientService httpClient,
//        BenchmarkService benchmark,
//        MemoryProfiler memoryProfiler,
//        LoggingService logging,
//        DatabaseService database)
//    {
//        _httpClient = httpClient;
//        _benchmark = benchmark;
//        _memoryProfiler = memoryProfiler;
//        _logging = logging;
//        _database = database;

//        SendRequestCommand = new RelayCommand(async _ => await SendRequestAsync());
//        RunBenchmarkCommand = new RelayCommand(async _ => await RunBenchmarkAsync());
//        TakeMemorySnapshotCommand = new RelayCommand(_ => TakeMemorySnapshot());
//        LoadHistoryCommand = new RelayCommand(async _ => await LoadHistoryAsync());

//        MemorySnapshots = new ObservableCollection<MemorySnapshot>();
//        LogEntries = new ObservableCollection<LogEntry>();
//    }

//    public string Url
//    {
//        get => _url;
//        set => SetProperty(ref _url, value);
//    }

//    public string Method
//    {
//        get => _method;
//        set => SetProperty(ref _method, value);
//    }

//    public string RequestBody
//    {
//        get => _requestBody;
//        set => SetProperty(ref _requestBody, value);
//    }

//    public string ResponseBody
//    {
//        get => _responseBody;
//        set => SetProperty(ref _responseBody, value);
//    }

//    public int StatusCode
//    {
//        get => _statusCode;
//        set => SetProperty(ref _statusCode, value);
//    }

//    public long ResponseTime
//    {
//        get => _responseTime;
//        set => SetProperty(ref _responseTime, value);
//    }

//    public bool IsLoading
//    {
//        get => _isLoading;
//        set => SetProperty(ref _isLoading, value);
//    }

//    public ObservableCollection<MemorySnapshot> MemorySnapshots { get; }
//    public ObservableCollection<LogEntry> LogEntries { get; }

//    public ICommand SendRequestCommand { get; }
//    public ICommand RunBenchmarkCommand { get; }
//    public ICommand TakeMemorySnapshotCommand { get; }
//    public ICommand LoadHistoryCommand { get; }

//    private async Task SendRequestAsync()
//    {
//        IsLoading = true;
//        try
//        {
//            var request = new HttpRequestDetails
//            {
//                Url = Url,
//                Method = Method,
//                Body = RequestBody
//            };

//            var response = await _httpClient.SendRequestAsync(request);

//            ResponseBody = response.ResponseBody;
//            StatusCode = response.StatusCode;
//            ResponseTime = response.ResponseTime;

//            await _logging.LogRequestAsync(request, response);
//        }
//        finally
//        {
//            IsLoading = false;
//        }
//    }

//    private async Task RunBenchmarkAsync()
//    {
//        IsLoading = true;
//        try
//        {
//            var request = new HttpRequestDetails
//            {
//                Url = Url,
//                Method = Method,
//                Body = RequestBody
//            };

//            var progress = new Progress<int>();
//            var result = await _benchmark.RunBenchmarkAsync(request, 10, progress);

//            ResponseBody = $"Benchmark Results:\n" +
//                          $"Total: {result.TotalRequests}\n" +
//                          $"Successful: {result.SuccessfulRequests}\n" +
//                          $"Average: {result.AverageResponseTime:F2}ms\n" +
//                          $"Min: {result.MinResponseTime}ms\n" +
//                          $"Max: {result.MaxResponseTime}ms";
//        }
//        finally
//        {
//            IsLoading = false;
//        }
//    }

//    private void TakeMemorySnapshot()
//    {
//        var snapshot = _memoryProfiler.TakeSnapshot();
//        MemorySnapshots.Add(snapshot);
//    }

//    private async Task LoadHistoryAsync()
//    {
//        var logs = await _database.GetRecentLogsAsync();
//        LogEntries.Clear();
//        foreach (var log in logs)
//        {
//            LogEntries.Add(log);
//        }
//    }
//}

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using WpfTestingTool.Interfaces;
using WpfTestingTool.Services;

namespace WpfTestingTool.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly HttpClientService _httpClient;
    private readonly BenchmarkService _benchmark;
    private readonly MemoryProfiler _memoryProfiler;
    private readonly LoggingService _logging;
    private readonly DatabaseService _database;
    private readonly ExportService _exportService;
    private readonly DispatcherTimerService _dispatcherTimer;

    private bool _isSuccess;
    private string? _errorCode;
    private string? _errorMessage;
    private string? _errorDetails;
    private Dictionary<string, string> _headers = new();

    private string _url = "https://api.example.com";
    private string _method = "GET";
    private string _requestBody = string.Empty;
    private string _responseBody = string.Empty;
    private int _statusCode;
    private long _responseTime;
    private bool _isLoading;

    private readonly IDateTimeService _dateTimeService;
    private readonly DispatcherTimer _timer;
    private string _currentTimeText;
    public string CurrentTimeText
    {
        get => _currentTimeText;
        set
        {
            _currentTimeText = value;
            OnPropertyChanged();
        }
    }


    public MainViewModel(
        HttpClientService httpClient,
        BenchmarkService benchmark,
        MemoryProfiler memoryProfiler,
        LoggingService logging,
        DatabaseService database,
        ExportService exportService,
        DispatcherTimerService dispatcherTimer,
        IDateTimeService dateTimeService)
    {
        _httpClient = httpClient;
        _benchmark = benchmark;
        _memoryProfiler = memoryProfiler;
        _logging = logging;
        _dateTimeService = dateTimeService;
        _dispatcherTimer = dispatcherTimer;
        _database = database;
        _exportService = exportService;

        SendRequestCommand = new RelayCommand(async _ => await SendRequestAsync());
        RunBenchmarkCommand = new RelayCommand(async _ => await RunBenchmarkAsync());
        TakeMemorySnapshotCommand = new RelayCommand(_ => TakeMemorySnapshot());
        LoadHistoryCommand = new RelayCommand(async _ => await LoadHistoryAsync());
        ClearLogsCommand = new RelayCommand(_ => ClearLogs());

        MemorySnapshots = new ObservableCollection<MemorySnapshot>();
        LogEntries = new ObservableCollection<LogEntry>();
        RealtimeLogs = new ObservableCollection<LogMessage>();

        RequestMemoryUsages = new ObservableCollection<RequestMemoryUsage>();
        ForceGCCommand = new RelayCommand(_ => ForceGC());
        LoadMemoryDataCommand = new RelayCommand(async _ => await LoadMemoryDataAsync());
        ExportMemoryDataCommand = new RelayCommand(async _ => await ExportMemoryDataAsync());

        // Add initial log
        AddLog("INFO", "Application started", "System initialized successfully");

        //ShowTimer();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += (s, e) => RefreshTime();
        _timer.Start();

        RefreshTime();
    }

    private void RefreshTime()
    {
        // Request the domain data, and apply the presentation-specific format
        DateTime now = _dateTimeService.GetCurrentTime();
        // d = day, M = month, y = year, H = 24-hour
        CurrentTimeText = now.ToString("dd/MM/yyyy HH:mm:ss");
    }

    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public string Url
    {
        get => _url;
        set => SetProperty(ref _url, value);
    }

    public string Method
    {
        get => _method;
        set => SetProperty(ref _method, value);
    }

    public string RequestBody
    {
        get => _requestBody;
        set => SetProperty(ref _requestBody, value);
    }

    public string ResponseBody
    {
        get => _responseBody;
        set => SetProperty(ref _responseBody, value);
    }

    public int StatusCode
    {
        get => _statusCode;
        set => SetProperty(ref _statusCode, value);
    }

    public long ResponseTime
    {
        get => _responseTime;
        set => SetProperty(ref _responseTime, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public bool IsSuccess
    {
        get => _isSuccess;
        set => SetProperty(ref _isSuccess, value);
    }

    public string? ErrorCode
    {
        get => _errorCode;
        set => SetProperty(ref _errorCode, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string? ErrorDetails
    {
        get => _errorDetails;
        set => SetProperty(ref _errorDetails, value);
    }

    public Dictionary<string, string> Headers
    {
        get => _headers;
        set => SetProperty(ref _headers, value);
    }

    public ObservableCollection<MemorySnapshot> MemorySnapshots { get; }
    public ObservableCollection<LogEntry> LogEntries { get; }
    public ObservableCollection<LogMessage> RealtimeLogs { get; }
    public ObservableCollection<RequestMemoryUsage> RequestMemoryUsages { get; }

    public ICommand SendRequestCommand { get; }
    public ICommand RunBenchmarkCommand { get; }
    public ICommand TakeMemorySnapshotCommand { get; }
    public ICommand LoadHistoryCommand { get; }
    public ICommand ClearLogsCommand { get; }

    public ICommand ForceGCCommand { get; }
    public ICommand LoadMemoryDataCommand { get; }
    public ICommand ExportMemoryDataCommand { get; }
    public ICommand TrackRequestMemoryCommand { get; }

    public String TextTimer { get; set; }

    private async Task SendRequestAsync()
    {
        IsLoading = true;
        AddLog("INFO", "Request Started", $"{Method} {Url}");

        try
        {
            var request = new HttpRequestDetails
            {
                Url = Url,
                Method = Method,
                Body = RequestBody
            };

            // Measure memory usage
            var memoryUsage = await _memoryProfiler.MeasureRequestMemoryAsync(
                async () =>
                {
                    var response = await _httpClient.SendRequestAsync(request);

                    // Update UI properties
                    ResponseBody = response.ResponseBody;
                    StatusCode = response.StatusCode;
                    ResponseTime = response.ResponseTime;
                    IsSuccess = response.IsSuccess;
                    ErrorCode = response.ErrorCode;
                    ErrorMessage = response.ErrorMessage;
                    ErrorDetails = response.ErrorDetails;
                    Headers = response.Headers;

                    if (response.IsSuccess)
                    {
                        AddLog("SUCCESS", "Request Completed",
                            $"Status: {response.StatusCode}, Time: {response.ResponseTime}ms");
                    }
                    else
                    {
                        AddLog("ERROR", "Request Failed",
                            $"Error: {response.ErrorCode} - {response.ErrorMessage}");
                    }

                    await _logging.LogRequestAsync(request, response);
                },
                Url,
                Method
            );

            // Save and display memory usage
            await _database.SaveRequestMemoryUsageAsync(memoryUsage);
            RequestMemoryUsages.Insert(0, memoryUsage);

            AddLog("INFO", "Memory Usage",
                $"Delta: {memoryUsage.MemoryDeltaFormatted}, {memoryUsage.GCImpact}");
        }
        catch (Exception ex)
        {
            AddLog("ERROR", "Request Exception", ex.Message);
            IsSuccess = false;
            ErrorCode = "EXCEPTION";
            ErrorMessage = ex.Message;
            ErrorDetails = ex.ToString();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ForceGC()
    {
        AddLog("INFO", "Garbage Collection", "Forcing GC...");
        _memoryProfiler.ForceGarbageCollection();
        AddLog("SUCCESS", "Garbage Collection", "GC completed");
        TakeMemorySnapshot();
    }

    private async Task LoadMemoryDataAsync()
    {
        AddLog("INFO", "Loading Memory Data", "Fetching memory usage data...");

        try
        {
            var data = await _database.GetRequestMemoryUsageAsync();
            RequestMemoryUsages.Clear();
            foreach (var item in data)
            {
                RequestMemoryUsages.Add(item);
            }

            AddLog("SUCCESS", "Memory Data Loaded", $"{data.Count} entries loaded");
        }
        catch (Exception ex)
        {
            AddLog("ERROR", "Failed to Load Memory Data", ex.Message);
        }
    }

    private async Task ExportMemoryDataAsync()
    {
        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|JSON files (*.json)|*.json",
                FileName = $"memory-usage-{DateTime.Now:yyyy-MM-dd-HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                if (dialog.FilterIndex == 1) // CSV
                {
                    await ExportMemoryToCsvAsync(dialog.FileName);
                }
                else // JSON
                {
                    await _exportService.ExportToJsonAsync(RequestMemoryUsages.ToList(), dialog.FileName);
                }

                AddLog("SUCCESS", "Memory Data Exported", dialog.FileName);
            }
        }
        catch (Exception ex)
        {
            AddLog("ERROR", "Export Failed", ex.Message);
        }
    }

    private async Task ExportMemoryToCsvAsync(string filePath)
    {
        var lines = new List<string>
    {
        "Timestamp,Method,Url,MemoryBefore,MemoryAfter,MemoryDelta,WorkingSetDelta,GCCollections"
    };

        lines.AddRange(RequestMemoryUsages.Select(m =>
            $"{m.Timestamp:yyyy-MM-dd HH:mm:ss},{m.Method},{m.Url},{m.MemoryBeforeFormatted},{m.MemoryAfterFormatted},{m.MemoryDeltaFormatted},{m.WorkingSetDeltaFormatted},{m.TotalGCCollections}"));

        await File.WriteAllLinesAsync(filePath, lines);
    }

    private async Task RunBenchmarkAsync()
    {
        IsLoading = true;
        AddLog("INFO", "Benchmark Started", $"Running 10 iterations on {Url}");

        try
        {
            var request = new HttpRequestDetails
            {
                Url = Url,
                Method = Method,
                Body = RequestBody
            };

            var progress = new Progress<int>(percent =>
            {
                AddLog("DEBUG", "Benchmark Progress", $"{percent}% completed");
            });

            var result = await _benchmark.RunBenchmarkAsync(request, 10, progress);

            ResponseBody = $"Benchmark Results:\n" +
                          $"Total: {result.TotalRequests}\n" +
                          $"Successful: {result.SuccessfulRequests}\n" +
                          $"Failed: {result.FailedRequests}\n" +
                          $"Average: {result.AverageResponseTime:F2}ms\n" +
                          $"Min: {result.MinResponseTime}ms\n" +
                          $"Max: {result.MaxResponseTime}ms\n" +
                          $"Median: {result.MedianResponseTime:F2}ms";

            AddLog("SUCCESS", "Benchmark Completed",
                $"Avg: {result.AverageResponseTime:F2}ms, Success Rate: {result.SuccessfulRequests}/{result.TotalRequests}");
        }
        catch (Exception ex)
        {
            AddLog("ERROR", "Benchmark Failed", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void TakeMemorySnapshot()
    {
        var snapshot = _memoryProfiler.TakeSnapshot();
        MemorySnapshots.Add(snapshot);

        AddLog("INFO", "Memory Snapshot",
            $"Working Set: {snapshot.WorkingSetFormatted}, Managed: {snapshot.ManagedMemoryFormatted}");
    }

    private async Task LoadHistoryAsync()
    {
        AddLog("INFO", "Loading History", "Fetching recent logs from database...");

        try
        {
            var logs = await _database.GetRecentLogsAsync();
            LogEntries.Clear();
            foreach (var log in logs)
            {
                LogEntries.Add(log);
            }

            AddLog("SUCCESS", "History Loaded", $"{logs.Count} entries loaded");
        }
        catch (Exception ex)
        {
            AddLog("ERROR", "Failed to Load History", ex.Message);
        }
    }

    private void ClearLogs()
    {
        RealtimeLogs.Clear();
        AddLog("INFO", "Logs Cleared", "All real-time logs have been cleared");
    }

    private void AddLog(string level, string message, string? details = null)
    {
        var logMessage = new LogMessage
        {
            Timestamp = DateTime.Now,
            Level = level,
            Message = message,
            Details = details
        };

        // Add to beginning of collection (newest first)
        RealtimeLogs.Insert(0, logMessage);

        // Keep only last 1000 logs to prevent memory issues
        if (RealtimeLogs.Count > 1000)
        {
            RealtimeLogs.RemoveAt(RealtimeLogs.Count - 1);
        }
    }

    private void ShowTimer()
    {
        TextTimer = _dispatcherTimer.SetupTimer();
        AddLog("INFO", "Current Time", TextTimer);
    }
}

public record LogMessage
{
    public DateTime Timestamp { get; init; }
    public string Level { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? Details { get; init; }

    public string FormattedTimestamp => Timestamp.ToString("HH:mm:ss.fff");

    public string LevelIcon => Level switch
    {
        "SUCCESS" => "✅",
        "ERROR" => "❌",
        "WARNING" => "⚠️",
        "INFO" => "ℹ️",
        "DEBUG" => "🔍",
        _ => "📝"
    };
}