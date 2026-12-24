using System.Collections.Generic;

namespace ChangZhouAnShunShengMingXian.Dto;

/// <summary>
/// 控制器表Ext
/// </summary>
public class CtrExt
{

    /// <summary>
    /// 是否独立式
    /// </summary>
    public string Isindep { get; set; }

    /// <summary>
    /// 门头照片
    /// </summary>
    public List<string> DoorheadImg { get; set; } = new List<string>();


    /// <summary>
    /// 普通照片
    /// </summary>
    public List<string> NormalImg { get; set; } = new List<string>();

}
