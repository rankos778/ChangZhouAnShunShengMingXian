using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChangZhouAnShunShengMingXian
{
    /// <summary>
    /// SIM卡表
    ///</summary>
    [SugarTable("SimCard")]
    [Tenant(CommonConst.ConfigId_Zxzy)]
    public class SimCard
    {
        /// <summary>
        /// Id 
        ///</summary>
        [SugarColumn(ColumnName = "Id", IsPrimaryKey = true)]
        public long Id { get; set; }
        /// <summary>
        /// 供应商代码 
        ///</summary>
        [SugarColumn(ColumnName = "Supplier")]
        public string Supplier { get; set; }
        /// <summary>
        /// ICCID卡号 
        ///</summary>
        [SugarColumn(ColumnName = "ICCID")]
        public string ICCID { get; set; }
        /// <summary>
        /// IMEI码 
        ///</summary>
        [SugarColumn(ColumnName = "IMEI")]
        public string IMEI { get; set; }
        /// <summary>
        /// IMSI卡号 
        ///</summary>
        [SugarColumn(ColumnName = "IMSI")]
        public string IMSI { get; set; }
        /// <summary>
        /// 激活时间 
        ///</summary>
        [SugarColumn(ColumnName = "ActiveTime")]
        public DateTime? ActiveTime { get; set; }
        /// <summary>
        /// 到期时间 
        ///</summary>
        [SugarColumn(ColumnName = "ExpireTime")]
        public DateTime? ExpireTime { get; set; }
        /// <summary>
        /// 省 
        ///</summary>
        [SugarColumn(ColumnName = "Province")]
        public string Province { get; set; }
        /// <summary>
        /// 市 
        ///</summary>
        [SugarColumn(ColumnName = "City")]
        public string City { get; set; }
        /// <summary>
        /// 区 
        ///</summary>
        [SugarColumn(ColumnName = "Area")]
        public string Area { get; set; }
        /// <summary>
        /// 项目名称 
        ///</summary>
        [SugarColumn(ColumnName = "ProjectName")]
        public string ProjectName { get; set; }
        /// <summary>
        /// 详细地址 
        ///</summary>
        [SugarColumn(ColumnName = "Address")]
        public string Address { get; set; }
        /// <summary>
        /// 办事处 
        ///</summary>
        [SugarColumn(ColumnName = "Office")]
        public string Office { get; set; }
        /// <summary>
        /// 业务员 
        ///</summary>
        [SugarColumn(ColumnName = "Salesman")]
        public string Salesman { get; set; }
        /// <summary>
        /// 备注 
        ///</summary>
        [SugarColumn(ColumnName = "Remark")]
        public string Remark { get; set; }
        /// <summary>
        /// 创建时间 
        ///</summary>
        [SugarColumn(ColumnName = "CreatedTime")]
        public DateTime? CreatedTime { get; set; }
        /// <summary>
        /// 更新时间 
        ///</summary>
        [SugarColumn(ColumnName = "UpdatedTime")]
        public DateTime? UpdatedTime { get; set; }
        /// <summary>
        /// 创建用户ID 
        ///</summary>
        [SugarColumn(ColumnName = "CreatedUserId")]
        public long? CreatedUserId { get; set; }
        /// <summary>
        /// 创建人用户名 
        ///</summary>
        [SugarColumn(ColumnName = "CreatedUserName")]
        public string CreatedUserName { get; set; }
        /// <summary>
        /// 修改人ID 
        ///</summary>
        [SugarColumn(ColumnName = "UpdatedUserId")]
        public long? UpdatedUserId { get; set; }
        /// <summary>
        /// 修改人用户名 
        ///</summary>
        [SugarColumn(ColumnName = "UpdatedUserName")]
        public string UpdatedUserName { get; set; }
        /// <summary>
        /// 是否删除 
        ///</summary>
        [SugarColumn(ColumnName = "IsDeleted")]
        public bool? IsDeleted { get; set; }
    }
}
