

using ChangZhouAnShunShengMingXian.Dto;

namespace ChangZhouAnShunShengMingXian;

/// <summary>
/// 探测器表
/// </summary>
[Tenant(CommonConst.ConfigId_Yk)]
[SugarTable("DetectorTable")]
public class DetectorTable
{
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "ProID")]
    public int ProID { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "CtrID")]
    public int CtrID { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "DevID")]
    public int DevID { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "DevType")]
    public int DevType { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "Nongdu")]
    public int Nongdu { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "State")]
    public int State { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "DevProp", IsJson = true)]
    public DtcDevPro DevProp { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "Ext")]
    public string Ext { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "DetTime")]
    public string DetTime { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((1))
    ///</summary>
    [SugarColumn(ColumnName = "Threshold")]
    public int? Threshold { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "GasUnit")]
    public int GasUnit { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "GasType")]
    public int GasType { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((1))
    ///</summary>
    [SugarColumn(ColumnName = "GasPrecision")]
    public int GasPrecision { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((1000))
    ///</summary>
    [SugarColumn(ColumnName = "GasRange")]
    public int? GasRange { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((250))
    ///</summary>
    [SugarColumn(ColumnName = "LowAlarmThreshold")]
    public int? LowAlarmThreshold { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((500))
    ///</summary>
    [SugarColumn(ColumnName = "HighAlarmThreshold")]
    public int? HighAlarmThreshold { get; set; }
    /// <summary>
    /// 探测器在svg地图中的坐标x 
    /// 默认值: ('0')
    ///</summary>
    [SugarColumn(ColumnName = "PositionX")]
    public string PositionX { get; set; }
    /// <summary>
    /// 探测器在svg图纸中的坐标y 
    /// 默认值: ('0')
    ///</summary>
    [SugarColumn(ColumnName = "PositionY")]
    public string PositionY { get; set; }
    /// <summary>
    /// 设备编号，由用户自定义 
    /// 默认值: ('')
    ///</summary>
    [SugarColumn(ColumnName = "DevNo")]
    public string DevNo { get; set; }
    /// <summary>
    /// 探测器负责人姓名 
    /// 默认值: ('')
    ///</summary>
    [SugarColumn(ColumnName = "UserName")]
    public string UserName { get; set; }
    /// <summary>
    /// 探测器负责人电话 
    /// 默认值: ('')
    ///</summary>
    [SugarColumn(ColumnName = "PhoneNumber")]
    public string PhoneNumber { get; set; }
    /// <summary>
    /// 探测器图片url 
    /// 默认值: ('')
    ///</summary>
    [SugarColumn(ColumnName = "ImgUrl")]
    public string ImgUrl { get; set; }
    /// <summary>
    /// 探测器百度地图坐标lng 
    /// 默认值: ('0')
    ///</summary>
    [SugarColumn(ColumnName = "Lng")]
    public string Lng { get; set; }
    /// <summary>
    /// 探测器百度地图坐标lat 
    /// 默认值: ('0')
    ///</summary>
    [SugarColumn(ColumnName = "Lat")]
    public string Lat { get; set; }
    /// <summary>
    ///  
    /// 默认值: ('')
    ///</summary>
    [SugarColumn(ColumnName = "Addr")]
    public string Addr { get; set; }
}