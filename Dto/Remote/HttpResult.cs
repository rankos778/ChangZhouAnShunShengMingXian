using Newtonsoft.Json.Linq;

namespace ChangZhouAnShunShengMingXian;

public class HttpResult<T>
{
    /// <summary>
    ///     状态码,0:成功,其他值失败,
    /// </summary>
    public int code { get; set; }


    /// <summary>
    ///     消息
    /// </summary>
    public string msg { get; set; }


    /// <summary>
    ///     数据
    /// </summary>
    public T data { get; set; }
}
