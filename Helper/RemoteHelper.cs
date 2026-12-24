using Furion.RemoteRequest.Extensions;
using NewLife.Serialization;
using Polly;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ChangZhouAnShunShengMingXian.Helper;

public class RemoteHelper : ISingleton
{
    private readonly ILogger<RemoteHelper> _logger;
    private readonly ISimpleRedis _simpleRedis;
    private readonly string appId = "20240226049654";
    private readonly string appkey = "327B4B8DD47911EE97A0FA163E6B2D25";

    public RemoteHelper(ILogger<RemoteHelper> logger, ISimpleRedis simpleRedis)
    {
        _logger = logger;
        _simpleRedis = simpleRedis;
    }

    /// <summary>
    ///     post请求
    /// </summary>
    /// <param name="api"></param>
    /// <param name="body"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public async Task<HttpResult<object>> RemotePost<T>(string api, T body)
    {
        // 【关键1】定义超时+重试策略（避免单次超时失败，且异常不扩散）
        var retryPolicy = Policy
            // 捕获超时异常、HttpRequest异常
            .Handle<TaskCanceledException>(ex => ex.InnerException is TimeoutException)
            .Or<HttpRequestException>()
            .Or<JsonException>()
            // 重试2次，间隔2秒（指数退避，避免频繁重试）
            .WaitAndRetryAsync(2,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                (ex, timespan, retryCount) =>
                {
                    _logger.LogWarning(ex, $"请求{api}失败，第{retryCount}次重试（间隔{timespan.TotalSeconds}秒）");
                });
        // 单次请求超时时间（延长到60秒，可根据业务调整）
        var timeoutPolicy = Policy.TimeoutAsync(TimeSpan.FromSeconds(30));
        try
        {
            // 【关键2】用策略包裹请求，异常隔离
            var result = await retryPolicy.WrapAsync(timeoutPolicy).ExecuteAsync(async () =>
            {
                var hearder = await GetHearder();
                _logger.LogInformation($"{body.ToJson()}");
                return await api.SetClient(string.Empty)
                    .SetBody(body, "application/json").SetHeaders(hearder)
                    .SetJsonSerialization(default, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = null
                    }).OnRequesting((client, req) =>
                    {
                    }).OnResponsing((client, req) =>
                    {
                        // res 为 HttpResponseMessage 对象
                    }).OnException((client, res, errors) =>
                    {
                        _logger.LogError(errors);
                    }).PostAsAsync<HttpResult<object>>();
            });
            if (result != null)
            {
                string innerJson = JsonSerializer.Serialize(result.data);
                JsonNode innerNode = JsonNode.Parse(innerJson);
                if (innerNode?["code"]?.ToString() != CommonConst.Api_Success.ToString())
                {
                    _logger.LogWarning($"http请求失败:{result.code}  {result.msg} 请求内容:{body.ToJson()}");
                    _simpleRedis.Remove(CommonConst.Redis_XinHaoSiToken);
                }
            }

            return result ?? new HttpResult<object> { code = 11, msg = "响应为空" };
        }
        catch (TimeoutException ex)
        {
            // 捕获策略超时异常
            _logger.LogError(ex, $"请求{api}超时（60秒），请求内容：{body.ToJson()}");
            // 返回兜底结果，不抛异常（避免线程终止）
            return new HttpResult<object> { code = 12, msg = "请求超时" };
        }
        catch (Exception ex)
        {
            // 捕获所有其他异常
            _logger.LogError(ex, $"请求{api}异常，请求内容：{body.ToJson()}");
            // 返回兜底结果，不抛异常
            return new HttpResult<object> { code = 12, msg = $"请求异常：{ex.Message}" };
        }
    }

    public async Task<HttpResult<object>> RemoteGet<T>(string api, T query)
    {
        var hearder = await GetHearder();
        _logger.LogDebug($"{query.ToJson()}");
        var result = await api.SetClient(string.Empty)
            .SetBody(query).SetHeaders(hearder)
            .SetJsonSerialization(default, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null
            }).OnRequesting((client, req) =>
            {
            }).OnResponsing((client, req) =>
            {
                // res 为 HttpResponseMessage 对象
            }).OnException((client, res, errors) =>
            {
                _logger.LogError(errors);
            }).GetAsAsync<HttpResult<object>>();
        if (result.code != CommonConst.Api_Success)
        {
            _logger.LogWarning($"http请求失败:{result.code}  {result.msg} 请求内容:{query.ToJson()}");
            _simpleRedis.Remove(CommonConst.Redis_XinHaoSiToken);
        }
        return result;
    }


    /// <summary>
    ///     获取token
    /// </summary>
    /// <returns></returns>
    //public async Task<string> GetToken()
    //{
    //    //从redis拿
    //    var token = _simpleRedis.Get<string>(CommonConst.Redis_XinHaoSiToken);
    //    if (string.IsNullOrEmpty(token))
    //    {
    //        var userName = App.Configuration["XinHaoSi:UserName"];
    //        var password = App.Configuration["XinHaoSi:Password"];
    //        var query = new
    //        {
    //            userName,
    //            password
    //        };
    //        var result = await "userLogin".SetClient(string.Empty).SetQueries(query).OnRequesting((client, req) =>
    //        {
    //        }).OnResponsing((client, req) =>
    //        {
    //            // res 为 HttpResponseMessage 对象
    //        }).OnException((client, res, errors) =>
    //        {
    //            _logger.LogError(errors);
    //        }).GetAsAsync<HttpResult<string>>();
    //        if (result.code == CommonConst.Api_Success)
    //        {
    //            _logger.LogInformation("token请求成功");
    //            token = result.data;
    //            _simpleRedis.Set(CommonConst.Redis_XinHaoSiToken, token, TimeSpan.FromMinutes(90));
    //        }
    //        else
    //        {
    //            token = "";
    //            _logger.LogError($"token获取失败:{result.msg}");
    //        }
    //    }
    //    return token;
    //}

    /// <summary>
    /// </summary>
    /// <returns></returns>
    private async Task<Dictionary<string, object>> GetHearder()
    {
        long times = GetTimeStamp();
        string nonce = GenerateNonce();
        return new Dictionary<string, object> { { "x-ng-appId", appId }, { "x-ng-timestamp", times }, { "x-ng-nonce", nonce }, { "x-ng-signature", GenerateNgSignature(appId, appkey, nonce, times.ToString()) } };
    }
    /// <summary>
    /// 获取当前的时间戳
    /// </summary>
    /// <returns></returns>
    public static long GetTimeStamp()
    {
        DateTime timeStamp = new DateTime(1970, 1, 1);  //得到1970年的时间戳
        return (DateTime.UtcNow.Ticks - timeStamp.Ticks) / 10000000;
    }

    /// <summary>
    /// 生成随机Nonce字符串（默认32位）
    /// </summary>
    public static string GenerateNonce(int length = 8)
    {
        if (length <= 0) length = 8;
        var random = new Random();
        string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789abcdefghijklmnopqrstuvwxyz";
        char[] nonceChars = new char[length];
        for (int i = 0; i < length; i++)
        {
            nonceChars[i] = chars[random.Next(chars.Length)];
        }
        return new string(nonceChars);
    }

    /// <summary>
    /// 生成 x-ng-signature 签名
    /// </summary>
    /// <param name="appId">应用ID</param>
    /// <param name="appKey">系统分配的AppKey</param>
    /// <param name="nonce">随机字符串</param>
    /// <param name="timestamp">时间戳（毫秒/秒，需与服务端一致）</param>
    /// <returns>MD5加密后转大写的签名</returns>
    public static string GenerateNgSignature(string appId, string appKey, string nonce, string timestamp)
    {
        // 参数校验
        if (string.IsNullOrEmpty(appId)) throw new ArgumentNullException(nameof(appId));
        if (string.IsNullOrEmpty(appKey)) throw new ArgumentNullException(nameof(appKey));
        if (string.IsNullOrEmpty(nonce)) throw new ArgumentNullException(nameof(nonce));
        if (string.IsNullOrEmpty(timestamp)) throw new ArgumentNullException(nameof(timestamp));

        // 按顺序拼接字符串
        string rawString = $"{appId}{appKey}{nonce}{timestamp}";

        // MD5加密并转大写
        using (MD5 md5 = MD5.Create())
        {
            byte[] bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(rawString));
            StringBuilder sb = new StringBuilder();
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("X2")); // X2 表示大写十六进制
            }
            return sb.ToString();
        }
    }
}
