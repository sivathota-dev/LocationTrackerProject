using LocationTrackerProject.Models;
using SQLite;

namespace LocationTrackerProject.Services;

/// <summary>Encapsulates SQLite persistence rather than mixing SQL into the view.</summary>
public sealed class LocationRepository
{
    private readonly SQLiteAsyncConnection _database = new(
        Path.Combine(FileSystem.AppDataDirectory, "locations.db3"));
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;

    private async Task InitializeAsync()
    {
        if (_initialized) return;

        await _initializeLock.WaitAsync();
        try
        {
            if (_initialized) return;
            await _database.CreateTableAsync<LocationRecord>();
            _initialized = true;
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    public async Task SaveAsync(LocationRecord record)
    {
        await InitializeAsync();
        await _database.InsertAsync(record);
    }

    public async Task<List<LocationRecord>> GetRecentAsync(int maxRows = 2000)
    {
        await InitializeAsync();
        return await _database.Table<LocationRecord>()
            .OrderByDescending(item => item.RecordedUtc)
            .Take(maxRows)
            .ToListAsync();
    }

    public async Task<int> GetCountAsync()
    {
        await InitializeAsync();
        return await _database.Table<LocationRecord>().CountAsync();
    }
}
