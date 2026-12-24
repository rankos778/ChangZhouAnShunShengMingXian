using ChangZhouAnShunShengMingXian.Dto.AnShun;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ChangZhouAnShunShengMingXian.Helper;

/// <summary>安顺开放接口客户端。每次请求重新生成时间戳和签名。</summary>
public sealed class AnShunApiClient
{
    private const string Version = "v1.0";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public AnShunApiClient(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public Task SendUserAsync(GasUser data, CancellationToken cancellationToken = default) =>
        PostAsync("/open/data/v1/rqyh", data, cancellationToken);

    public Task SendPointAsync(MonitoringPoint data, CancellationToken cancellationToken = default) =>
        PostAsync("/open/data/v1/jcd", data, cancellationToken);

    public Task SendDeviceAsync(MonitoringDevice data, CancellationToken cancellationToken = default) =>
        PostAsync("/open/data/v1/jcsb", data, cancellationToken);

    public Task SendReadingAsync(RealtimeReading data, CancellationToken cancellationToken = default) =>
        PostAsync(string.IsNullOrWhiteSpace(_configuration["AnShun:RealtimePath"])
            ? "/open/data/v1/ssjcAs" : _configuration["AnShun:RealtimePath"]!, data, cancellationToken);

    private async Task PostAsync<T>(string path, T data, CancellationToken cancellationToken)
    {
        var baseUrl = _configuration["AnShun:BaseUrl"];
        var appId = _configuration["AnShun:AppId"];
        var appSecret = _configuration["AnShun:AppSecret"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appSecret))
            throw new InvalidOperationException("安顺接口配置 AnShun:BaseUrl/AppId/AppSecret 不完整。");

        var syncTime = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm:ss");
        switch (data)
        {
            case GasUser user: user.tbsj = syncTime; break;
            case MonitoringPoint point: point.tbsj = syncTime; break;
            case MonitoringDevice device: device.tbsj = syncTime; break;
            case RealtimeReading reading: reading.TBSJ = syncTime; break;
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        var signText = $"AppId={appId}&AppSecret={appSecret}&Version={Version}&Timestamp={timestamp}";
        var sign = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(signText))).ToLowerInvariant();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), path.TrimStart('/')));
        request.Headers.Add("Version", Version);
        request.Headers.Add("Timestamp", timestamp);
        request.Headers.Add("AppId", appId);
        request.Headers.Add("Sign", sign);
        request.Content = JsonContent.Create(data, options: JsonOptions);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var preview = body.Replace('\r', ' ').Replace('\n', ' ');
            if (preview.Length > 160) preview = preview[..160];
            throw new HttpRequestException(
                $"安顺接口 {path} HTTP {(int)response.StatusCode}，内容类型 {response.Content.Headers.ContentType}，响应：{preview}",
                null, response.StatusCode);
        }
        var result = await response.Content.ReadFromJsonAsync<AnShunResponse>(JsonOptions, cancellationToken);
        if (result?.code != 0 && result?.code != 200)
            throw new InvalidOperationException($"安顺接口 {path} 返回失败：{result?.code} {result?.msg ?? "响应为空"}");
    }

    private sealed class AnShunResponse
    {
        public int? code { get; set; }
        public string? msg { get; set; }
    }
}
