using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChangZhouAnShunShengMingXian.Dto
{
    public class OutPutMqtt
    {
        public string ID { get; set; }
        /// <summary>
        /// 标识码
        /// </summary>
        public string BSM { get; set; }
        /// <summary>
        /// 设备标识码
        /// </summary>
        public string SBBSM { get; set; }
        /// <summary>
        /// 点位标识码
        /// </summary>
        public string DWBSM { get; set; }
        /// <summary>
        /// 检测指标
        /// </summary>
        public string JCZB { get; set; } = "浓度爆炸下限百分比";
        /// <summary>
        /// 检测值
        /// </summary>
        public string JCZ { get; set; }
        /// <summary>
        /// 检测值单位
        /// </summary>
        public string JCZDW { get; set; } = "LEL%";
        /// <summary>
        /// 检测采集时间
        /// </summary>
        public string JCCJSJ { get; set; }
        /// <summary>
        /// 检测设备时间
        /// </summary>
        public string JCSBSJ { get; set; }
        /// <summary>
        /// 备注
        /// </summary>
        public string BZ { get; set; } = "报警浓度监测指标信息";
        /// <summary>
        /// 设备状态（1(未使用)/2(正常)/3(试运行)/4(故障)/5(维修)/6(报废)）
        /// </summary>
        public string SBZT { get; set; }
        /// <summary>
        /// 原始库主键标识
        /// </summary>
        public string YSKZJBZ { get; set; }
        /// <summary>
        /// 数据同步状态
        /// </summary>
        public string SJTBZT { get; set; } = "I";
        /// <summary>
        /// 同步时间
        /// </summary>
        public string TBSJ { get; set; }
        /// <summary>
        /// 数据类型
        /// </summary>
        public string DATATYPE { get; set; } = "RQJCZT";


    }

    public class OutPutRedis
    {
        public DateTime senddate { get; set; }
        public int? dtccount { get; set; }
    }

    public class OutPutExcel
    {
        public string ID { get; set; }
        /// <summary>
        /// 标识码
        /// </summary>
        public string BSM { get; set; }
        /// <summary>
        /// 设备标识码
        /// </summary>
        public string SBBSM { get; set; }
        /// <summary>
        /// 点位标识码
        /// </summary>
        public string DWBSM { get; set; }
        /// <summary>
        /// 原始库主键标识
        /// </summary>
        public string YSKZJBZ { get; set; }
    }


    public class SendM
    {
        public List<OutPutMqtt> outPuts { get; set; } = new List<OutPutMqtt>();
    }
}
