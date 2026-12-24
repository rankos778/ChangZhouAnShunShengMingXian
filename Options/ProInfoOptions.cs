using Furion.ConfigurableOptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChangZhouAnShunShengMingXian;

/// <summary>
/// 项目配置
/// </summary>
public class ProInfoOptions : IConfigurableOptions
{
    /// <summary>
    /// 项目id列表
    /// </summary>
    public List<int> Ids { get; set; }
}
