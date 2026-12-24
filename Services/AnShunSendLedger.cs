using Microsoft.Data.Sqlite;

namespace ChangZhouAnShunShengMingXian.Services;

/// <summary>本地发送台账：成功后登记单条数据，三类数据均完成后登记 ProID。</summary>
public sealed class AnShunSendLedger
{
    private readonly string _databasePath;
    internal string DatabasePath => _databasePath;

    public AnShunSendLedger(IConfiguration configuration)
    {
        var configured = configuration["AnShun:LedgerPath"];
        _databasePath = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "ChangZhouAnShunShengMingXian", "anshun-send.db")
            : Path.GetFullPath(configured, AppContext.BaseDirectory);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        var seedPath = Path.Combine(AppContext.BaseDirectory, "DB", "anshun-sent-seed.db");
        if (!File.Exists(_databasePath) && File.Exists(seedPath))
        {
            var temporary = $"{_databasePath}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.Copy(seedPath, temporary);
                try { File.Move(temporary, _databasePath); }
                catch (IOException) when (File.Exists(_databasePath)) { }
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS AnShunSendRecord (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProID INTEGER NOT NULL,
                EntityType TEXT NOT NULL,
                SourceKey TEXT NOT NULL,
                State INTEGER NOT NULL,
                CreateTime TEXT NOT NULL,
                UpdateTime TEXT NOT NULL,
                IsDelete INTEGER NOT NULL DEFAULT 0,
                UNIQUE (EntityType, SourceKey)
            );
            CREATE INDEX IF NOT EXISTS IX_AnShunSendRecord_ProID ON AnShunSendRecord (ProID);
            CREATE TABLE IF NOT EXISTS AnShunProjectSendRecord (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProID INTEGER NOT NULL UNIQUE,
                CreateTime TEXT NOT NULL,
                UpdateTime TEXT NOT NULL,
                IsDelete INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS AnShunBatchProjectRecord (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BatchNo INTEGER NOT NULL,
                ProID INTEGER NOT NULL UNIQUE,
                CreateTime TEXT NOT NULL,
                UpdateTime TEXT NOT NULL,
                IsDelete INTEGER NOT NULL DEFAULT 0
            );
            CREATE INDEX IF NOT EXISTS IX_AnShunBatchProjectRecord_BatchNo
                ON AnShunBatchProjectRecord (BatchNo);
            CREATE TABLE IF NOT EXISTS AnShunDeviceStateRecord (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProID INTEGER NOT NULL,
                DeviceKey TEXT NOT NULL UNIQUE,
                CurrentStatus INTEGER NOT NULL,
                PendingStatus INTEGER NULL,
                CreateTime TEXT NOT NULL,
                UpdateTime TEXT NOT NULL,
                IsDelete INTEGER NOT NULL DEFAULT 0
            );
            CREATE INDEX IF NOT EXISTS IX_AnShunDeviceStateRecord_ProID
                ON AnShunDeviceStateRecord (ProID);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>首次锁定当前 100 个项目；以后重启只继续这一批，不自动扩大范围。</summary>
    public async Task<IReadOnlyList<int>> GetOrCreateFirstBatchAsync(
        IReadOnlyList<int> eligibleProIds, int expectedCount, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        var existing = new List<int>();
        await using (var query = connection.CreateCommand())
        {
            query.Transaction = transaction;
            query.CommandText = "SELECT ProID FROM AnShunBatchProjectRecord WHERE BatchNo=1 AND IsDelete=0 ORDER BY ProID";
            await using var reader = await query.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) existing.Add(reader.GetInt32(0));
        }
        if (existing.Count == 0)
        {
            if (eligibleProIds.Count != expectedCount || eligibleProIds.Distinct().Count() != expectedCount)
                throw new InvalidOperationException(
                    $"首批应有 {expectedCount} 个项目，当前 DtuState=0 查到 {eligibleProIds.Count} 个，未发送。 ");
            await using var check = connection.CreateCommand();
            check.Transaction = transaction;
            check.CommandText = "SELECT EXISTS(SELECT 1 FROM AnShunSendRecord) OR EXISTS(SELECT 1 FROM AnShunProjectSendRecord)";
            if (Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken)) != 0)
                throw new InvalidOperationException("发送台账已有记录但没有首批名单，需人工核对。 ");
            foreach (var proId in eligibleProIds)
            {
                await using var insert = connection.CreateCommand();
                insert.Transaction = transaction;
                insert.CommandText = """
                    INSERT INTO AnShunBatchProjectRecord
                        (BatchNo, ProID, CreateTime, UpdateTime, IsDelete)
                    VALUES (1, $proId, $now, $now, 0)
                    """;
                insert.Parameters.AddWithValue("$proId", proId);
                insert.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken);
            }
            existing.AddRange(eligibleProIds.OrderBy(x => x));
        }
        if (existing.Count != expectedCount || existing.Except(eligibleProIds).Any())
            throw new InvalidOperationException("首批项目数不符，或部分项目已不满足 DtuState=0；未发送。 ");
        transaction.Commit();
        return existing;
    }

    public async Task<bool> IsProjectCompleteAsync(int proId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM AnShunProjectSendRecord WHERE ProID=$proId AND IsDelete=0)";
        command.Parameters.AddWithValue("$proId", proId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 0;
    }

    public async Task<(bool BatchExists, bool InFirstBatch)> GetFirstBatchMembershipAsync(
        int proId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(SELECT 1 FROM AnShunBatchProjectRecord WHERE BatchNo=1 AND IsDelete=0),
                   EXISTS(SELECT 1 FROM AnShunBatchProjectRecord WHERE BatchNo=1 AND ProID=$proId AND IsDelete=0)
            """;
        command.Parameters.AddWithValue("$proId", proId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetInt32(0) != 0, reader.GetInt32(1) != 0);
    }

    /// <returns>需要发送时为 true；已成功发送过时为 false；状态不确定时抛错。</returns>
    public async Task<bool> BeginRowAsync(
        int proId, string entityType, string sourceKey, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO AnShunSendRecord
                (ProID, EntityType, SourceKey, State, CreateTime, UpdateTime, IsDelete)
            VALUES ($proId, $entityType, $sourceKey, 0, $now, $now, 0)
            """;
        command.Parameters.AddWithValue("$proId", proId);
        command.Parameters.AddWithValue("$entityType", entityType);
        command.Parameters.AddWithValue("$sourceKey", sourceKey);
        command.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 1) return true;

        command.Parameters.Clear();
        command.CommandText = "SELECT ProID, State FROM AnShunSendRecord WHERE EntityType=$entityType AND SourceKey=$sourceKey AND IsDelete=0";
        command.Parameters.AddWithValue("$entityType", entityType);
        command.Parameters.AddWithValue("$sourceKey", sourceKey);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken) && reader.GetInt32(0) == proId && reader.GetInt32(1) == 1)
            return false;
        throw new InvalidOperationException($"{entityType}/{sourceKey} 存在未确认的发送记录，需核对对方平台后再继续。 ");
    }

    public async Task FinishRowAsync(string entityType, string sourceKey, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE AnShunSendRecord SET State=1, UpdateTime=$now
            WHERE EntityType=$entityType AND SourceKey=$sourceKey AND State=0 AND IsDelete=0
            """;
        command.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$entityType", entityType);
        command.Parameters.AddWithValue("$sourceKey", sourceKey);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"{entityType}/{sourceKey} 发送成功，但写入本地台账失败。 ");
    }

    public async Task CancelPendingRowAsync(
        int proId, string entityType, string sourceKey, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DELETE FROM AnShunSendRecord
            WHERE ProID=$proId AND EntityType=$entityType AND SourceKey=$sourceKey AND State=0
            """;
        command.Parameters.AddWithValue("$proId", proId);
        command.Parameters.AddWithValue("$entityType", entityType);
        command.Parameters.AddWithValue("$sourceKey", sourceKey);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"{entityType}/{sourceKey} 未找到可撤销的 Pending 记录。 ");
    }

    public async Task<IReadOnlyList<(int ProId, string SourceKey, string CreateTime)>>
        ListPendingRealtimeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ProID, SourceKey, CreateTime FROM AnShunSendRecord
            WHERE EntityType='ssjc' AND State=0 AND IsDelete=0 ORDER BY Id
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var records = new List<(int ProId, string SourceKey, string CreateTime)>();
        while (await reader.ReadAsync(cancellationToken))
            records.Add((reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
        return records;
    }

    public async Task<int> DiscardPendingRealtimeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM AnShunSendRecord
            WHERE EntityType='ssjc' AND State=0 AND IsDelete=0
            """;
        var discarded = await command.ExecuteNonQueryAsync(cancellationToken);
        command.CommandText = """
            UPDATE AnShunDeviceStateRecord
            SET PendingStatus=NULL, UpdateTime=$now
            WHERE PendingStatus IS NOT NULL AND IsDelete=0
            """;
        command.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        discarded += await command.ExecuteNonQueryAsync(cancellationToken);
        transaction.Commit();
        return discarded;
    }

    public async Task CompleteProjectAsync(int proId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO AnShunProjectSendRecord
                (ProID, CreateTime, UpdateTime, IsDelete)
            VALUES ($proId, $now, $now, 0)
            """;
        command.Parameters.AddWithValue("$proId", proId);
        command.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>状态 2 为基础数据初始值；只有状态变化时才准备发送。</summary>
    public async Task<bool> BeginDeviceStateTransitionAsync(
        int proId, string deviceKey, int targetStatus, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        int? currentStatus = null;
        int? pendingStatus = null;
        await using (var query = connection.CreateCommand())
        {
            query.Transaction = transaction;
            query.CommandText = """
                SELECT ProID, CurrentStatus, PendingStatus FROM AnShunDeviceStateRecord
                WHERE DeviceKey=$deviceKey AND IsDelete=0
                """;
            query.Parameters.AddWithValue("$deviceKey", deviceKey);
            await using var reader = await query.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                if (reader.GetInt32(0) != proId)
                    throw new InvalidOperationException($"设备 {deviceKey} 的项目归属与台账不一致。 ");
                currentStatus = reader.GetInt32(1);
                pendingStatus = reader.IsDBNull(2) ? null : reader.GetInt32(2);
            }
        }
        if (pendingStatus.HasValue)
            throw new InvalidOperationException($"设备 {deviceKey} 有未确认的状态 {pendingStatus}，需核对对方平台。 ");
        if ((currentStatus ?? 2) == targetStatus) return false;

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$proId", proId);
        command.Parameters.AddWithValue("$deviceKey", deviceKey);
        command.Parameters.AddWithValue("$targetStatus", targetStatus);
        command.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        command.CommandText = currentStatus.HasValue
            ? """
                UPDATE AnShunDeviceStateRecord SET PendingStatus=$targetStatus, UpdateTime=$now
                WHERE ProID=$proId AND DeviceKey=$deviceKey AND PendingStatus IS NULL AND IsDelete=0
                """
            : """
                INSERT INTO AnShunDeviceStateRecord
                    (ProID, DeviceKey, CurrentStatus, PendingStatus, CreateTime, UpdateTime, IsDelete)
                VALUES ($proId, $deviceKey, 2, $targetStatus, $now, $now, 0)
                """;
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"设备 {deviceKey} 的状态准备失败。 ");
        transaction.Commit();
        return true;
    }

    public async Task CompleteDeviceStateTransitionAsync(
        int proId, string deviceKey, int targetStatus, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE AnShunDeviceStateRecord
            SET CurrentStatus=$targetStatus, PendingStatus=NULL, UpdateTime=$now
            WHERE ProID=$proId AND DeviceKey=$deviceKey
              AND PendingStatus=$targetStatus AND IsDelete=0
            """;
        command.Parameters.AddWithValue("$proId", proId);
        command.Parameters.AddWithValue("$deviceKey", deviceKey);
        command.Parameters.AddWithValue("$targetStatus", targetStatus);
        command.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"设备 {deviceKey} 状态已请求成功，但本地台账未确认。 ");
    }

    public async Task CancelDeviceStateTransitionAsync(
        int proId, string deviceKey, int targetStatus, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE AnShunDeviceStateRecord
            SET PendingStatus=NULL, UpdateTime=$now
            WHERE ProID=$proId AND DeviceKey=$deviceKey
              AND PendingStatus=$targetStatus AND IsDelete=0
            """;
        command.Parameters.AddWithValue("$proId", proId);
        command.Parameters.AddWithValue("$deviceKey", deviceKey);
        command.Parameters.AddWithValue("$targetStatus", targetStatus);
        command.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"设备 {deviceKey} 未找到可撤销的状态变更。 ");
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection($"Data Source={_databasePath}");
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
