using NewLife.Serialization;
using Shiny.MqttMessage.Enum;
using Shiny.MqttMessage.ThirdPush;
using SimpleMQTT;
using SimpleRedis;
using ChangZhouAnShunShengMingXian.Services;
using System.Collections.Concurrent;
using System.Text;

namespace ChangZhouAnShunShengMingXian;

/// <summary>接收 MQTT 消息并写入 Redis 队列。</summary>
public class Worker : BackgroundService
{
    private static readonly TimeSpan FlushInterval = TimeSpan.FromMilliseconds(500);
    private readonly ILogger<Worker> _logger;
    private readonly IMqttClientManager _mqttClientManager;
    private readonly ISimpleRedis _simpleRedis;
    private readonly AnShunRealtimeQueueState _queueState;
    private readonly string _topic;
    private readonly bool _enabled;
    private readonly ConcurrentQueue<PushMessage> _pendingQueue = new();

    public Worker(
        ILogger<Worker> logger,
        IMqttClientManager mqttClientManager,
        ISimpleRedis simpleRedis,
        AnShunRealtimeQueueState queueState,
        IConfiguration configuration)
    {
        _logger = logger;
        _mqttClientManager = mqttClientManager;
        _simpleRedis = simpleRedis;
        _queueState = queueState;
        _topic = configuration["AnShun:MqttTopic"]
            ?? throw new InvalidOperationException("缺少 AnShun:MqttTopic 配置。");
        _enabled = configuration.GetValue<bool>("AnShun:EnableRealtimeSend");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled) return;
        var topic = _topic;
        var key = CommonConst.Redis_Key;
        _simpleRedis.Remove(key);
        _logger.LogInformation("旧实时消息队列已清空，开始订阅频道:{Topic}", topic);
        await _mqttClientManager.GetClient("Shiny").SubscribeAsync(topic, e =>
        {
            try
            {
                var data = Encoding.UTF8.GetString(e.Payload.Data).ToJsonEntity<PushMessage>();
                if (data != null && data.PushType is PushType.Change or PushType.Heart or PushType.OffLine)
                    _pendingQueue.Enqueue(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MQTT 消息解析失败，主题 {Topic}", e.Topic);
            }
        });
        _queueState.MarkReady();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(FlushInterval, stoppingToken);
                FlushPendingMessages(key);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis批量写入失败");
            }
        }
        FlushPendingMessages(key);
    }

    private void FlushPendingMessages(string key)
    {
        if (_pendingQueue.IsEmpty) return;
        var batch = new List<PushMessage>();
        while (_pendingQueue.TryDequeue(out var message)) batch.Add(message);
        if (batch.Count == 0) return;
        var messages = DeduplicateHeartMessages(batch);
        var failed = 0;
        Exception? firstError = null;
        for (var i = 0; i < messages.Count; i++)
        {
            try
            {
                _simpleRedis.AddQueue(key, messages[i]);
            }
            catch (Exception ex)
            {
                failed++;
                firstError ??= ex;
            }
        }
        if (firstError is not null)
            _logger.LogError(firstError, "Redis 写入失败，已丢弃 {Count} 条实时消息，不补发。", failed);
    }

    private static List<PushMessage> DeduplicateHeartMessages(List<PushMessage> messages)
    {
        var result = new List<PushMessage>();
        var heartIndexes = new Dictionary<(int ProId, int CtrId), int>();
        foreach (var message in messages)
        {
            if (message.PushType != PushType.Heart)
            {
                result.Add(message);
                continue;
            }
            var heartData = message.Data.ToJson().ToJsonEntity<YunKongThirdPush>();
            if (heartData == null)
            {
                result.Add(message);
                continue;
            }
            var controllerKey = (heartData.ProId, heartData.CtrId);
            if (heartIndexes.TryGetValue(controllerKey, out var index))
                result[index] = message;
            else
            {
                heartIndexes[controllerKey] = result.Count;
                result.Add(message);
            }
        }
        return result;
    }
}
