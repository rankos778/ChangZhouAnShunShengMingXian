using ChangZhouAnShunShengMingXian.Dto.AnShun;
using ChangZhouAnShunShengMingXian.Helper;
using System.Security.Authentication;

namespace ChangZhouAnShunShengMingXian.Services;

/// <summary>按项目先后发送用户、点位、设备；成功后记录 ProID。</summary>
public sealed class AnShunBaseDataSyncService
{
    private const string TargetSql = """
        SELECT p.ProID FROM ProjectTable AS p
        WHERE p.RegionGroupID = 18 AND p.DtuState = 0
          AND p.BeltlineGroupID IN (
              SELECT g.BeltlineGroupID FROM ProGroupTable AS g
              WHERE g.RegionGroupID = 18 AND g.GroupName LIKE N'%安顺%'
          )
        ORDER BY p.ProID
        """;

    private readonly IConfiguration _configuration;
    private readonly AnShunApiClient _api;
    private readonly AnShunSendLedger _ledger;
    private readonly ILogger<AnShunBaseDataSyncService> _logger;

    public AnShunBaseDataSyncService(
        IConfiguration configuration,
        AnShunApiClient api,
        AnShunSendLedger ledger,
        ILogger<AnShunBaseDataSyncService> logger)
    {
        _configuration = configuration;
        _api = api;
        _ledger = ledger;
        _logger = logger;
    }

    public async Task SendEligibleProjectsAsync(CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("AnShun:EnableBaseDataSend"))
            throw new InvalidOperationException("安顺基础数据发送开关未开启。 ");
        if (string.IsNullOrWhiteSpace(_configuration["AnShun:BaseUrl"]) ||
            string.IsNullOrWhiteSpace(_configuration["AnShun:AppId"]) ||
            string.IsNullOrWhiteSpace(_configuration["AnShun:AppSecret"]))
            throw new InvalidOperationException("安顺 HTTP 连接配置不完整，未开始发送。 ");

        var eligibleProIds = (await DbContext.Db.GetConnection(CommonConst.ConfigId_Yk)
                .Ado.SqlQueryAsync<int>(TargetSql))
            .Distinct().OrderBy(x => x).ToArray();
        if (eligibleProIds.Length == 0) return;

        var configuredPath = _configuration["AnShun:BaseDataWorkbook"];
        var workbookPath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(configuredPath)
                ? "安顺生命线字段填写表_204项目.xlsx" : configuredPath,
            AppContext.BaseDirectory);
        await _ledger.InitializeAsync(cancellationToken);
        var expectedFirstBatch = _configuration.GetValue<int>("AnShun:ExpectedFirstBatchCount");
        var firstBatch = await _ledger.GetOrCreateFirstBatchAsync(
            eligibleProIds, expectedFirstBatch, cancellationToken);
        var batches = AnShunBaseDataWorkbook.Load(workbookPath, firstBatch.ToHashSet());

        _logger.LogInformation("安顺基础数据候选项目 {Count} 个，监测点 {PointCount} 条，设备 {DeviceCount} 条。",
            batches.Count, batches.Sum(x => x.Points.Count), batches.Sum(x => x.Devices.Count));
        foreach (var batch in batches)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await _ledger.IsProjectCompleteAsync(batch.ProId, cancellationToken)) continue;
            await SendRowAsync(batch.ProId, "rqyh", batch.User.yskzjbz,
                () => _api.SendUserAsync(batch.User, cancellationToken), cancellationToken);
            foreach (var point in batch.Points)
                await SendRowAsync(batch.ProId, "jcd", point.yskzjbz,
                    () => _api.SendPointAsync(point, cancellationToken), cancellationToken);
            foreach (var device in batch.Devices)
                await SendRowAsync(batch.ProId, "jcsb", device.yskzjbz,
                    () => _api.SendDeviceAsync(device, cancellationToken), cancellationToken);
            await _ledger.CompleteProjectAsync(batch.ProId, cancellationToken);
            _logger.LogInformation("安顺基础数据项目 {ProId} 已全部成功并记录。", batch.ProId);
        }
    }

    private async Task SendRowAsync(
        int proId, string entityType, string sourceKey, Func<Task> send, CancellationToken cancellationToken)
    {
        if (!await _ledger.BeginRowAsync(proId, entityType, sourceKey, cancellationToken)) return;
        try
        {
            await send();
        }
        catch (HttpRequestException ex) when (ex.InnerException is AuthenticationException)
        {
            // TLS 握手失败时 HTTP 请求尚未发出，可安全撤销待确认记录。
            await _ledger.CancelPendingRowAsync(proId, entityType, sourceKey, cancellationToken);
            throw;
        }
        await _ledger.FinishRowAsync(entityType, sourceKey, cancellationToken);
    }
}
