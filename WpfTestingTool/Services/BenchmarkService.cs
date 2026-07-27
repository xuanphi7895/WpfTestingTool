using System.Diagnostics;

namespace WpfTestingTool.Services;

public class BenchmarkService
{
    private readonly HttpClientService _httpClient;

    public BenchmarkService(HttpClientService httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<BenchmarkResult> RunBenchmarkAsync(
        HttpRequestDetails request,
        int iterations,
        IProgress<int>? progress = null)
    {
        var results = new List<long>();
        var errors = 0;

        for (int i = 0; i < iterations; i++)
        {
            try
            {
                var response = await _httpClient.SendRequestAsync(request);
                results.Add(response.ResponseTime);
            }
            catch
            {
                errors++;
            }

            progress?.Report((i + 1) * 100 / iterations);
        }

        return new BenchmarkResult
        {
            TotalRequests = iterations,
            SuccessfulRequests = iterations - errors,
            FailedRequests = errors,
            AverageResponseTime = results.Any() ? results.Average() : 0,
            MinResponseTime = results.Any() ? results.Min() : 0,
            MaxResponseTime = results.Any() ? results.Max() : 0,
            MedianResponseTime = CalculateMedian(results)
        };
    }

    private double CalculateMedian(List<long> values)
    {
        if (!values.Any()) return 0;

        var sorted = values.OrderBy(x => x).ToList();
        int mid = sorted.Count / 2;

        return sorted.Count % 2 == 0
            ? (sorted[mid - 1] + sorted[mid]) / 2.0
            : sorted[mid];
    }
}

public record BenchmarkResult
{
    public int TotalRequests { get; init; }
    public int SuccessfulRequests { get; init; }
    public int FailedRequests { get; init; }
    public double AverageResponseTime { get; init; }
    public long MinResponseTime { get; init; }
    public long MaxResponseTime { get; init; }
    public double MedianResponseTime { get; init; }
}