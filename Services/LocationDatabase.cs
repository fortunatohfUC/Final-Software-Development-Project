using LocationTracker.Models;
using SQLite;

namespace LocationTracker.Services;

/// <summary>
/// Wraps all SQLite persistence for <see cref="LocationRecord"/> objects.
/// The connection is created lazily so the database file is only opened the
/// first time the service is actually used.
/// </summary>
public class LocationDatabase
{
    private SQLiteAsyncConnection? _connection;

    /// <summary>
    /// Ensures the database connection exists and the backing table has been
    /// created. Called internally before every read or write.
    /// </summary>
    private async Task InitAsync()
    {
        if (_connection is not null)
        {
            return;
        }

        // Store the database in the platform-specific app data directory so it
        // survives app restarts and is sandboxed to this application.
        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "locations.db3");

        _connection = new SQLiteAsyncConnection(
            dbPath,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

        await _connection.CreateTableAsync<LocationRecord>();
    }

    /// <summary>
    /// Persists a single location reading to the database.
    /// </summary>
    /// <param name="record">The location point to save.</param>
    /// <returns>The number of rows inserted (normally 1).</returns>
    public async Task<int> SaveLocationAsync(LocationRecord record)
    {
        await InitAsync();
        return await _connection!.InsertAsync(record);
    }

    /// <summary>
    /// Returns every stored location ordered from oldest to newest.
    /// </summary>
    public async Task<List<LocationRecord>> GetLocationsAsync()
    {
        await InitAsync();
        return await _connection!
            .Table<LocationRecord>()
            .OrderBy(r => r.TimestampUtc)
            .ToListAsync();
    }

    /// <summary>
    /// Returns the total number of stored location records.
    /// </summary>
    public async Task<int> GetCountAsync()
    {
        await InitAsync();
        return await _connection!.Table<LocationRecord>().CountAsync();
    }

    /// <summary>
    /// Removes all stored location records. Useful for resetting the heat map.
    /// </summary>
    public async Task<int> ClearAsync()
    {
        await InitAsync();
        return await _connection!.DeleteAllAsync<LocationRecord>();
    }
}
