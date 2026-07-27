using Microsoft.Data.Sqlite;
using System.IO;

namespace WpfTestingTool.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "testingtool.db");
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS LogEntries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                Url TEXT NOT NULL,
                Method TEXT NOT NULL,
                StatusCode INTEGER NOT NULL,
                ResponseTime INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Collections (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                CreatedDate TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS RequestHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CollectionId INTEGER,
                Url TEXT NOT NULL,
                Method TEXT NOT NULL,
                Body TEXT,
                Headers TEXT,
                CreatedDate TEXT NOT NULL,
                FOREIGN KEY (CollectionId) REFERENCES Collections(Id)
            );

            CREATE TABLE IF NOT EXISTS MemorySnapshots (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                WorkingSet INTEGER NOT NULL,
                PrivateMemory INTEGER NOT NULL,
                ManagedMemory INTEGER NOT NULL,
                Gen0Collections INTEGER NOT NULL,
                Gen1Collections INTEGER NOT NULL,
                Gen2Collections INTEGER NOT NULL,
                Url TEXT,
                Method TEXT
            );

            CREATE TABLE IF NOT EXISTS RequestMemoryUsage (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                Url TEXT NOT NULL,
                Method TEXT NOT NULL,
                MemoryBefore INTEGER NOT NULL,
                MemoryAfter INTEGER NOT NULL,
                MemoryDelta INTEGER NOT NULL,
                WorkingSetBefore INTEGER NOT NULL,
                WorkingSetAfter INTEGER NOT NULL,
                WorkingSetDelta INTEGER NOT NULL,
                Gen0CollectionsBefore INTEGER NOT NULL,
                Gen0CollectionsAfter INTEGER NOT NULL,
                Gen1CollectionsBefore INTEGER NOT NULL,
                Gen1CollectionsAfter INTEGER NOT NULL,
                Gen2CollectionsBefore INTEGER NOT NULL,
                Gen2CollectionsAfter INTEGER NOT NULL
            );
        ";
        command.ExecuteNonQuery();
    }

    public async Task SaveLogEntryAsync(LogEntry entry)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO LogEntries (Timestamp, Url, Method, StatusCode, ResponseTime)
            VALUES (@timestamp, @url, @method, @statusCode, @responseTime)
        ";
        command.Parameters.AddWithValue("@timestamp", entry.Timestamp.ToString("o"));
        command.Parameters.AddWithValue("@url", entry.Url);
        command.Parameters.AddWithValue("@method", entry.Method);
        command.Parameters.AddWithValue("@statusCode", entry.StatusCode);
        command.Parameters.AddWithValue("@responseTime", entry.ResponseTime);

        await command.ExecuteNonQueryAsync();
    }

    public async Task SaveMemorySnapshotAsync(MemorySnapshot snapshot)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO MemorySnapshots 
            (Timestamp, WorkingSet, PrivateMemory, ManagedMemory, Gen0Collections, Gen1Collections, Gen2Collections, Url, Method)
            VALUES (@timestamp, @workingSet, @privateMemory, @managedMemory, @gen0, @gen1, @gen2, @url, @method)
        ";
        command.Parameters.AddWithValue("@timestamp", snapshot.Timestamp.ToString("o"));
        command.Parameters.AddWithValue("@workingSet", snapshot.WorkingSet);
        command.Parameters.AddWithValue("@privateMemory", snapshot.PrivateMemory);
        command.Parameters.AddWithValue("@managedMemory", snapshot.ManagedMemory);
        command.Parameters.AddWithValue("@gen0", snapshot.Gen0Collections);
        command.Parameters.AddWithValue("@gen1", snapshot.Gen1Collections);
        command.Parameters.AddWithValue("@gen2", snapshot.Gen2Collections);
        command.Parameters.AddWithValue("@url", snapshot.Url ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@method", snapshot.Method ?? (object)DBNull.Value);

        await command.ExecuteNonQueryAsync();
    }

    public async Task SaveRequestMemoryUsageAsync(RequestMemoryUsage usage)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO RequestMemoryUsage 
            (Timestamp, Url, Method, MemoryBefore, MemoryAfter, MemoryDelta, 
             WorkingSetBefore, WorkingSetAfter, WorkingSetDelta,
             Gen0CollectionsBefore, Gen0CollectionsAfter,
             Gen1CollectionsBefore, Gen1CollectionsAfter,
             Gen2CollectionsBefore, Gen2CollectionsAfter)
            VALUES (@timestamp, @url, @method, @memBefore, @memAfter, @memDelta,
                    @wsBefore, @wsAfter, @wsDelta,
                    @gen0Before, @gen0After, @gen1Before, @gen1After, @gen2Before, @gen2After)
        ";
        command.Parameters.AddWithValue("@timestamp", usage.Timestamp.ToString("o"));
        command.Parameters.AddWithValue("@url", usage.Url);
        command.Parameters.AddWithValue("@method", usage.Method);
        command.Parameters.AddWithValue("@memBefore", usage.MemoryBefore);
        command.Parameters.AddWithValue("@memAfter", usage.MemoryAfter);
        command.Parameters.AddWithValue("@memDelta", usage.MemoryDelta);
        command.Parameters.AddWithValue("@wsBefore", usage.WorkingSetBefore);
        command.Parameters.AddWithValue("@wsAfter", usage.WorkingSetAfter);
        command.Parameters.AddWithValue("@wsDelta", usage.WorkingSetDelta);
        command.Parameters.AddWithValue("@gen0Before", usage.Gen0CollectionsBefore);
        command.Parameters.AddWithValue("@gen0After", usage.Gen0CollectionsAfter);
        command.Parameters.AddWithValue("@gen1Before", usage.Gen1CollectionsBefore);
        command.Parameters.AddWithValue("@gen1After", usage.Gen1CollectionsAfter);
        command.Parameters.AddWithValue("@gen2Before", usage.Gen2CollectionsBefore);
        command.Parameters.AddWithValue("@gen2After", usage.Gen2CollectionsAfter);

        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<RequestMemoryUsage>> GetRequestMemoryUsageAsync(int count = 100)
    {
        var usageList = new List<RequestMemoryUsage>();

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, Timestamp, Url, Method, MemoryBefore, MemoryAfter, MemoryDelta,
                   WorkingSetBefore, WorkingSetAfter, WorkingSetDelta,
                   Gen0CollectionsBefore, Gen0CollectionsAfter,
                   Gen1CollectionsBefore, Gen1CollectionsAfter,
                   Gen2CollectionsBefore, Gen2CollectionsAfter
            FROM RequestMemoryUsage
            ORDER BY Timestamp DESC
            LIMIT @count
        ";
        command.Parameters.AddWithValue("@count", count);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            usageList.Add(new RequestMemoryUsage
            {
                Id = reader.GetInt32(0),
                Timestamp = DateTime.Parse(reader.GetString(1)),
                Url = reader.GetString(2),
                Method = reader.GetString(3),
                MemoryBefore = reader.GetInt64(4),
                MemoryAfter = reader.GetInt64(5),
                MemoryDelta = reader.GetInt64(6),
                WorkingSetBefore = reader.GetInt64(7),
                WorkingSetAfter = reader.GetInt64(8),
                WorkingSetDelta = reader.GetInt64(9),
                Gen0CollectionsBefore = reader.GetInt32(10),
                Gen0CollectionsAfter = reader.GetInt32(11),
                Gen1CollectionsBefore = reader.GetInt32(12),
                Gen1CollectionsAfter = reader.GetInt32(13),
                Gen2CollectionsBefore = reader.GetInt32(14),
                Gen2CollectionsAfter = reader.GetInt32(15)
            });
        }

        return usageList;
    }

    public async Task<List<LogEntry>> GetRecentLogsAsync(int count = 100)
    {
        var logs = new List<LogEntry>();

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, Timestamp, Url, Method, StatusCode, ResponseTime
            FROM LogEntries
            ORDER BY Timestamp DESC
            LIMIT @count
        ";
        command.Parameters.AddWithValue("@count", count);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            logs.Add(new LogEntry
            {
                Id = reader.GetInt32(0),
                Timestamp = DateTime.Parse(reader.GetString(1)),
                Url = reader.GetString(2),
                Method = reader.GetString(3),
                StatusCode = reader.GetInt32(4),
                ResponseTime = reader.GetInt64(5)
            });
        }

        return logs;
    }
}