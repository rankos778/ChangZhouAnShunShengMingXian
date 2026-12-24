using System.Collections.Generic;

namespace ChangZhouAnShunShengMingXian.Dto;

/// <summary>
/// 项目表Ext
/// </summary>
public class ProExt
{

    /// <summary>
    /// 控制器数量
    /// </summary>
    public string CtrCount { get; set; }


    /// <summary>
    /// 探测器数量
    /// </summary>
    public string DtcCount { get; set; }


    /// <summary>
    /// 门头照片
    /// </summary>
    public List<string> DoorheadImg { get; set; } = new List<string> { };

}