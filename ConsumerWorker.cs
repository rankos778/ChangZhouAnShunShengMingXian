using ChangZhouAnShunShengMingXian.Services;
using Shiny.MqttMessage.ThirdPush;

namespace ChangZhouAnShunShengMingXian;

/// <summary>消费 MQTT Redis 队列，并调用安顺实时转发服务。</summary>
public sealed class ConsumerWorker : BackgroundService
{
    private readonly ISimpleRedis _redis;
    private readonly AnShunRealtimeService _service;
    private readonly ILogger<ConsumerWorker> _logger;
    private readonly IConfiguration _configuration;
    private readonly AnShunRealtimeQueueState _queueState;

    public ConsumerWorker(
        ISimpleRedis redis, AnShunRealtimeService service,
        ILogger<ConsumerWorker> logger, IConfiguration configuration,
        AnShunRealtimeQueueState queueState)
    {
        _redis = redis;
        _service = service;
        _logger = logger;
        _configuration = configuration;
        _queueState = queueState;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue<bool>("AnShun:EnableRealtimeSend")) return;
        await _queueState.Ready.WaitAsync(stoppingToken);
        await _service.InitializeAsync(stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var messages = _redis.GetQueue<PushMessage>(CommonConst.Redis_Key).ToList();
                if (messages.Count == 0)
                {
                    await Task.Delay(2000, stoppingToken);
                    continue;
                }
                for (var i = 0; i < messages.Count; i++)
                {
                    try
                    {
                        await _service.ProcessAsync(messages[i], stoppingToken);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                    {
                        _logger.LogError(ex, "安顺实时消息发送失败，已丢弃本条，不补发。 ");
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "安顺实时消息队列处理失败。 ");
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }
}
