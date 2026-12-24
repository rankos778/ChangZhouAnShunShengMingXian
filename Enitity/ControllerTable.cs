using ChangZhouAnShunShengMingXian.Dto;

namespace ChangZhouAnShunShengMingXian;


/// <summary>
/// 控制器表
/// </summary>
[Tenant(CommonConst.ConfigId_Yk)]
public class ControllerTable
{
    /// <summary>
    /// 
    /// </summary>
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int id { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int ProID { get; set; }

    /// <summary>
    /// 控制器ID
    /// </summary>
    public int DevID { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public string DevType { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? HighAlarmCount { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? LowAlarmCount { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? BreakCount { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? DtcCount { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? InternalState { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? ChargeState { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? BatteryState { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? PowerState { get; set; }

    /// <summary>
    /// 
    /// </summary>
    [SugarColumn(IsJson = true)]
    public CtrDevProp DevProp { get; set; }

    /// <summary>
    /// 
    /// </summary>
    [SugarColumn(IsJson = true)]
    public CtrExt Ext { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public string DetTime { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? DtuState { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public string IMEI { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public int? CommunicationState { get; set; }
}
