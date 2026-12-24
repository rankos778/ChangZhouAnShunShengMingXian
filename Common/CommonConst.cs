namespace ChangZhouAnShunShengMingXian;

public class CommonConst
{
    /// <summary>
    ///     云控数据库ConfigId
    /// </summary>
    public const string ConfigId_Yk = "YunKong";

    /// <summary>
    ///     本地数据库ConfigId
    /// </summary>
    public const string ConfigId_Local = "Local";


    /// <summary>
    ///     中线智友数据库ConfigId
    /// </summary>
    public const string ConfigId_Zxzy = "Zxzy";

    /// <summary>
    ///     队列Key
    /// </summary>
    public const string Redis_Key = "shiny.AnShunShengMingXian";

    /// <summary>
    ///     项目和IMEI关系 key
    /// </summary>
    public const string Redis_IMEI = "ChangZhouAnShunShengMingXian:IMEI";

    /// <summary>
    ///     IMEI和控制器ID对应关系
    /// </summary>
    public const string Redis_IMEI_Ctr = "ChangZhouAnShunShengMingXian:IMEI_Ctr";

    /// <summary>
    ///     IMEI列表 key
    /// </summary>
    public const string Redis_IMEI_Dtc = "ChangZhouAnShunShengMingXian:IMEI_Dtc";

    /// <summary>
    ///     鑫豪斯token
    /// </summary>
    public const string Redis_XinHaoSiToken = "ChangZhouAnShunShengMingXian:Token";

    /// <summary>
    ///     请求成功的code
    /// </summary>
    public const int Api_Success = 200;
}
