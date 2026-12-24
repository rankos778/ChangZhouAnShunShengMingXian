using ChangZhouAnShunShengMingXian.Dto;

namespace ChangZhouAnShunShengMingXian;

/// <summary>
/// 项目表
///</summary>
[SugarTable("ProjectTable")]
[Tenant(CommonConst.ConfigId_Yk)]
public class ProjectTable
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
    [SugarColumn(ColumnName = "ProName")]
    public string ProName { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "ProAddr")]
    public string ProAddr { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "ProLocate", IsJson = true)]
    public ProLocate ProLocate { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "BussInfo")]
    public string BussInfo { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "CreateTime")]
    public string CreateTime { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "Ext", IsJson = true)]

    public ProExt Ext { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "DetTime")]
    public string DetTime { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "Maintenance")]
    public string Maintenance { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "ProState")]
    public int? ProState { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "ProInfos")]
    public string ProInfos { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "LowAlarmCount")]
    public int? LowAlarmCount { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "HighAlarmCount")]
    public int? HighAlarmCount { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "BreakCount")]
    public int? BreakCount { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "Province")]
    public string Province { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "City")]
    public string City { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "County")]
    public string County { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "PhoneList")]
    public string PhoneList { get; set; }
    /// <summary>
    ///  
    ///</summary>
    [SugarColumn(ColumnName = "DtuState")]
    public int? DtuState { get; set; }
    /// <summary>
    ///  
    /// 默认值: ('{}')
    ///</summary>
    [SugarColumn(ColumnName = "UserPhoneList")]
    public string UserPhoneList { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "ProType")]
    public int? ProType { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "RegionGroupID")]
    public int RegionGroupID { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "BeltlineGroupID")]
    public int BeltlineGroupID { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "GasUnit")]
    public int? GasUnit { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "GasType")]
    public int? GasType { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((1))
    ///</summary>
    [SugarColumn(ColumnName = "GasPrecision")]
    public int? GasPrecision { get; set; }
    /// <summary>
    ///  
    /// 默认值: ((100))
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
    ///  
    /// 默认值: ((0))
    ///</summary>
    [SugarColumn(ColumnName = "RecordTime")]
    public int? RecordTime { get; set; }
    /// <summary>
    ///  
    /// 默认值: ('shiny')
    ///</summary>
    [SugarColumn(ColumnName = "Cop")]
    public string Cop { get; set; }
}
