using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChangZhouAnShunShengMingXian
{
    /// <summary>
    /// IMEI表
    ///</summary>
    [SugarTable("IMEI")]
    [Tenant(CommonConst.ConfigId_Local)]
    public class IMEI
    {
        /// <summary>
        /// Id 
        ///</summary>
        [SugarColumn(ColumnName = "Id", IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }
        /// <summary>
        /// Imei 
        ///</summary>
        [SugarColumn(ColumnName = "Imei")]
        public string Imei { get; set; }
    }
}
