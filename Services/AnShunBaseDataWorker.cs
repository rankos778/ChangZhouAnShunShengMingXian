namespace ChangZhouAnShunShengMingXian.Services;

/// <summary>发送开关默认关闭；开启后仅执行已锁定的首批项目。</summary>
public sealed class AnShunBaseDataWorker : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly AnShunBaseDataSyncService _service;
    private readonly ILogger<AnShunBaseDataWorker> _logger;

    public AnShunBaseDataWorker(
        IConfiguration configuration,
        AnShunBaseDataSyncService service,
        ILogger<AnShunBaseDataWorker> logger)
    {
        _configuration = configuration;
        _service = service;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue<bool>("AnShun:EnableBaseDataSend"))
        {
            _logger.LogInformation("安顺基础数据发送开关关闭，本次不发送。 ");
            return;
        }

        try
        {
            await _service.SendEligibleProjectsAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception exception) { _logger.LogError(exception, "安顺基础数据发送未完成。 "); }
    }
}
