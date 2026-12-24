namespace ChangZhouAnShunShengMingXian.Services;

/// <summary>确保消费端在接收端清空旧队列并完成订阅后才开始取消息。</summary>
public sealed class AnShunRealtimeQueueState
{
    private readonly TaskCompletionSource<bool> _ready =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Ready => _ready.Task;

    public void MarkReady() => _ready.TrySetResult(true);
}
