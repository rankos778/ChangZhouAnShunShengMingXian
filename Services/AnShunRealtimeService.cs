using ChangZhouAnShunShengMingXian.Dto.AnShun;
using ChangZhouAnShunShengMingXian.Helper;
using NewLife.Serialization;
using Shiny.MqttMessage.Enum;
using Shiny.MqttMessage.ThirdPush;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace ChangZhouAnShunShengMingXian.Services;

/// <summary>把已完成基础数据的项目的 MQTT 消息映射为安顺实时监测和设备状态。</summary>
public sealed class AnShunRealtimeService
{
    private readonly IConfiguration _configuration;
    private readonly AnShunApiClient _api;
    private readonly AnShunSendLedger _ledger;
    private readonly ILogger<AnShunRealtimeService> _logger;
    private readonly ConcurrentDictionary<int, AnShunBaseDataBatch> _batches = new();

    public AnShunRealtimeService(
        IConfiguration configuration,
        AnShunApiClient api,
        AnShunSendLedger ledger,
        ILogger<AnShunRealtimeService> logger)
    {
        _configuration = configuration;
        _api = api;
        _ledger = ledger;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await _ledger.InitializeAsync(cancellationToken);
        var discarded = await _ledger.DiscardPendingRealtimeAsync(cancellationToken);
        if (discarded > 0)
            _logger.LogInformation("启动时丢弃旧实时数据或设备状态的待确认记录 {Count} 条，不补发。", discarded);
    }

    public async Task ProcessAsync(PushMessage message, CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("AnShun:EnableRealtimeSend")) return;
        switch (message.PushType)
        {
            case PushType.Change:
                var change = message.Data.ToJson().ToJsonEntity<YunKongNongduPush>();
                if (change is not null) await SendChangeAsync(change, cancellationToken);
                break;
            case PushType.Heart:
                var heart = message.Data.ToJson().ToJsonEntity<YunKongThirdPush>();
                if (heart is not null) await SendHeartAsync(heart, cancellationToken);
                break;
            case PushType.OffLine:
                var offline = message.Data.ToJson().ToJsonEntity<YunKongThirdPush>();
                if (offline is not null) await MarkOfflineAsync(offline, cancellationToken);
                break;
        }
    }

    private async Task SendChangeAsync(YunKongNongduPush message, CancellationToken cancellationToken)
    {
        if (!await IsReadyAsync(message.ProId, cancellationToken)) return;
        var key = DeviceKey(message.ProId, message.CtrId, message.DtcId);
        var device = GetBatch(message.ProId).Devices.SingleOrDefault(x => x.yskzjbz == key);
        if (device is null)
        {
            _logger.LogWarning("项目 {ProId} 未找到设备 {DeviceKey} 的 Excel 映射。", message.ProId, key);
            return;
        }
        await EnsureDeviceStatusAsync(message.ProId, device, 2, cancellationToken);
        await SendReadingAsync(message.ProId, device, message.DetTime,
            message.Nongdu / 10m, message.State > 8 ? 4 : 2, "change", cancellationToken);
    }

    private async Task SendHeartAsync(YunKongThirdPush message, CancellationToken cancellationToken)
    {
        if (!await IsReadyAsync(message.ProId, cancellationToken)) return;
        var prefix = $"shiny-{message.ProId}-{message.CtrId}-";
        var devices = GetBatch(message.ProId).Devices
            .Where(x => x.yskzjbz.StartsWith(prefix, StringComparison.Ordinal)).ToList();
        if (devices.Count == 0) return;
        var current = await DbContext.Db.GetConnection(CommonConst.ConfigId_Yk)
            .Queryable<DetectorTable>()
            .Where(x => x.ProID == message.ProId && x.CtrID == message.CtrId)
            .Select(x => new { x.DevID, x.Nongdu, x.State })
            .ToListAsync();
        var byDeviceId = current.ToDictionary(x => x.DevID);
        foreach (var device in devices)
        {
            var deviceId = int.Parse(device.yskzjbz[(prefix.Length)..]);
            if (!byDeviceId.TryGetValue(deviceId, out var detector))
                throw new InvalidOperationException($"心跳 {message.ProId}/{message.CtrId} 缺少探测器 {deviceId} 当前值。 ");
            await EnsureDeviceStatusAsync(message.ProId, device, 2, cancellationToken);
            await SendReadingAsync(message.ProId, device, message.DetTime,
                detector.Nongdu / 10m, detector.State > 8 ? 4 : 2, "heart", cancellationToken);
        }
    }

    private async Task MarkOfflineAsync(YunKongThirdPush message, CancellationToken cancellationToken)
    {
        if (!await IsReadyAsync(message.ProId, cancellationToken)) return;
        var prefix = $"shiny-{message.ProId}-{message.CtrId}-";
        foreach (var device in GetBatch(message.ProId).Devices
            .Where(x => x.yskzjbz.StartsWith(prefix, StringComparison.Ordinal)))
            await EnsureDeviceStatusAsync(message.ProId, device, 4, cancellationToken);
    }

    private async Task EnsureDeviceStatusAsync(
        int proId, MonitoringDevice device, int targetStatus, CancellationToken cancellationToken)
    {
        if (!await _ledger.BeginDeviceStateTransitionAsync(
            proId, device.yskzjbz, targetStatus, cancellationToken)) return;
        try
        {
            await _api.SendDeviceAsync(device with { sbzt = targetStatus, sjtbzt = "U" }, cancellationToken);
        }
        catch
        {
            await _ledger.CancelDeviceStateTransitionAsync(
                proId, device.yskzjbz, targetStatus, CancellationToken.None);
            throw;
        }
        await _ledger.CompleteDeviceStateTransitionAsync(
            proId, device.yskzjbz, targetStatus, cancellationToken);
    }

    private async Task SendReadingAsync(
        int proId, MonitoringDevice device, long collectTimestamp, decimal value,
        int state, string source, CancellationToken cancellationToken)
    {
        var rawKey = $"{device.yskzjbz}|{collectTimestamp}|{value}|{state}|{source}";
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey)))
            .ToLowerInvariant()[..32];
        var recordKey = $"shiny-{digest}";
        if (!await _ledger.BeginRowAsync(proId, "ssjc", recordKey, cancellationToken)) return;
        var reading = new RealtimeReading
        {
            BSM = recordKey, SBBSM = device.yskzjbz, DWBSM = device.dwbsm,
            JCZB = device.jczb, JCZ = value, JCZDW = "LEL%",
            JCCJSJ = ChinaTime(collectTimestamp),
            JCSBSJ = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm:ss"),
            SBZT = state, YSKZJBZ = recordKey, SJTBZT = "I"
        };
        try
        {
            await _api.SendReadingAsync(reading, cancellationToken);
        }
        catch
        {
            await _ledger.CancelPendingRowAsync(proId, "ssjc", recordKey, CancellationToken.None);
            throw;
        }
        await _ledger.FinishRowAsync("ssjc", recordKey, cancellationToken);
        if (source == "heart")
            _logger.LogInformation(
                "安顺心跳发送成功 ProID={ProId} 设备={DeviceKey} 点位={PointKey} 记录={RecordKey} 浓度={Value} 采集时间={CollectTime} 上报时间={ReportTime}",
                proId, reading.SBBSM, reading.DWBSM, recordKey, reading.JCZ,
                reading.JCCJSJ, reading.JCSBSJ);
    }

    private async Task<bool> IsReadyAsync(int proId, CancellationToken cancellationToken)
    {
        if (await _ledger.IsProjectCompleteAsync(proId, cancellationToken)) return true;
        var membership = await _ledger.GetFirstBatchMembershipAsync(proId, cancellationToken);
        if (!membership.BatchExists || membership.InFirstBatch)
            throw new InvalidOperationException($"项目 {proId} 的基础数据尚未完成，MQTT 消息稍后重试。 ");
        return false;
    }

    private AnShunBaseDataBatch GetBatch(int proId) => _batches.GetOrAdd(proId, id =>
    {
        var configured = _configuration["AnShun:BaseDataWorkbook"];
        var path = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
            ? "安顺生命线字段填写表_204项目.xlsx" : configured, AppContext.BaseDirectory);
        return AnShunBaseDataWorkbook.Load(path, new HashSet<int> { id }).Single();
    });

    private static string DeviceKey(int proId, int ctrId, int dtcId) =>
        $"shiny-{proId}-{ctrId}-{dtcId}";

    private static string ChinaTime(long timestamp)
    {
        var time = timestamp > 100_000_000_000
            ? DateTimeOffset.FromUnixTimeMilliseconds(timestamp)
            : DateTimeOffset.FromUnixTimeSeconds(timestamp);
        return time.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm:ss");
    }
}
