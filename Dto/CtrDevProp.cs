using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChangZhouAnShunShengMingXian.Dto;

/// <summary>
/// 控制器DevProp
/// </summary>
public class CtrDevProp
{
    /// <summary>
    /// 维保开始时间
    /// </summary>
    public long SignDate { get; set; }

    /// <summary>
    /// 维保结束时间
    /// </summary>
    public long EndDate { get; set; }
}
