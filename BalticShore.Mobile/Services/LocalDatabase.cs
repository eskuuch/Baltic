using BalticShore.Mobile.Models;
using SQLite;

namespace BalticShore.Mobile.Services;

public class LocalDatabase
{
    private SQLiteAsyncConnection? _database;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
    {
        if (_database != null)
            return _database;

        await _lock.WaitAsync();

        try
        {
            if (_database == null)
            {
                var path = Path.Combine(
                    FileSystem.AppDataDirectory,
                    "BalticShoreLocal.db3");

                _database = new SQLiteAsyncConnection(path);

                await _database.CreateTableAsync<LocalPollutionReport>();
            }

            return _database;
        }
        finally
        {
            _lock.Release();
        }
    }
    public async Task<LocalPollutionReport?> GetReportAsync(int localId)
    {
        var database = await GetDatabaseAsync();

        return await database.Table<LocalPollutionReport>()
            .Where(x => x.LocalId == localId)
            .FirstOrDefaultAsync();
    }
    public async Task<int> SaveReportAsync(LocalPollutionReport report)
    {
        var database = await GetDatabaseAsync();

        return await database.InsertAsync(report);
    }

    public async Task<List<LocalPollutionReport>> GetPendingReportsAsync()
    {
        var database = await GetDatabaseAsync();

        return await database.Table<LocalPollutionReport>()
            .Where(x => x.SyncStatus == "Ожидает синхронизации")
            .ToListAsync();
    }

    public async Task<List<LocalPollutionReport>> GetReportsByUserAsync(
        long authorId)
    {
        var database = await GetDatabaseAsync();

        return await database.Table<LocalPollutionReport>()
            .Where(x => x.AuthorId == authorId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<int> UpdateReportAsync(LocalPollutionReport report)
    {
        var database = await GetDatabaseAsync();

        return await database.UpdateAsync(report);
    }
}