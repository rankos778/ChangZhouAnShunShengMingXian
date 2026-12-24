using ChangZhouAnShunShengMingXian.Dto;
using NewLife.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Shiny.MqttMessage.Enum;
using Shiny.MqttMessage.ThirdPush;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Furion.Logging;
using MiniExcelLibs;
using NewLife;

namespace ChangZhouAnShunShengMingXian.Helper
{
    public class MqttHelper : ISingleton
    {
        private readonly RemoteHelper _remoteHelper;
        private readonly ILogger<MqttHelper> _logger;
        private readonly IMqttClientManager _mqttClientManager;
        private readonly SqlSugarProvider _db;
        private readonly ISimpleRedis _simpleRedis;
        List<OutPutMqtt> excel;
        //private readonly string[] names;
        public MqttHelper(ILogger<MqttHelper> logger, RemoteHelper remoteHelper, ISimpleRedis simpleRedis, IMqttClientManager mqttClientManager)
        {
            _logger = logger;
            _remoteHelper = remoteHelper;
            this._simpleRedis = simpleRedis;
            this._mqttClientManager = mqttClientManager;
            //names = Enum.GetNames(typeof(YunKongState));
            _db = DbContext.Db.GetConnection("YunKong");
            excel = MiniExcel.Query<OutPutMqtt>(Directory.GetCurrentDirectory() + "//生命线二期对方平台字段.xlsx").ToList();
        }

        public async Task SendFirst(YunKongNongduPush pushMessage)
        {
            try
            {
                if (pushMessage.CtrId >= 15 && pushMessage.CtrId <= 20)
                {
                    //var redisdata = _simpleRedis.HashGetOne<OutPutMqtt>(CommonConst.Redis_IMEI_Dtc, pushMessage.CtrId + "-" + pushMessage.DtcId);
                    var redisdata = excel.Find(x => x.ID == pushMessage.CtrId + "-" + pushMessage.DtcId);
                    if (redisdata != null)
                    {
                        SendM sendM = new SendM();
                        redisdata.JCZ = (pushMessage.Nongdu / 10.0).ToString();
                        redisdata.JCCJSJ = GetDateTime(pushMessage.DetTime).ToString("yyyy-MM-dd HH:mm:ss");
                        redisdata.JCSBSJ = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                        redisdata.SBZT = pushMessage.State > 8 ? "4" : "2";
                        redisdata.TBSJ = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                        sendM.outPuts.Add(redisdata);
                        var result = await _remoteHelper.RemotePost("iotManager/receiveNormal/statusReceive", sendM);
                        //_simpleRedis.HashDel<object>(CommonConst.Redis_IMEI_Dtc, new string[] { pushMessage.CtrId + "-" + pushMessage.DtcId });
                        //_simpleRedis.HashAdd(CommonConst.Redis_IMEI_Dtc, pushMessage.CtrId + "-" + pushMessage.DtcId, redisdata);
                    }
                }

            }
            catch (Exception ex)
            {
                _logger.LogError($"SendFirst:{ex.Message}", ex);
                throw;
            }

        }
        public async Task SendHeartNongDu(YunKongThirdPush pushMessage)
        {
            try
            {
                if (pushMessage.CtrId >= 15 && pushMessage.CtrId <= 20)
                {
                    var redisdata = _simpleRedis.HashGetOne<OutPutRedis>(CommonConst.Redis_IMEI_Ctr, pushMessage.CtrId.ToString());
                    if (redisdata != null)
                    {
                        TimeSpan timeSpan = DateTime.Now - redisdata.senddate;
                        if (timeSpan.TotalHours > 6)
                        {
                            for (global::System.Int32 i = 1; i <= redisdata.dtccount; i++)
                            {
                                var dtcdata = excel.Find(x => x.ID == pushMessage.CtrId + "-" + i);
                                if (dtcdata != null)
                                {
                                    SendM sendM = new SendM();
                                    if (dtcdata.JCZ.IsNullOrEmpty())
                                        dtcdata.JCZ = "0";
                                    dtcdata.JCCJSJ = GetDateTime(pushMessage.DetTime).ToString("yyyy-MM-dd HH:mm:ss");
                                    dtcdata.JCSBSJ = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                                    if (dtcdata.SBZT.IsNullOrEmpty())
                                        dtcdata.SBZT = "2";
                                    dtcdata.TBSJ = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                                    sendM.outPuts.Add(dtcdata);
                                    var result = await _remoteHelper.RemotePost("iotManager/receiveNormal/statusReceive", sendM);
                                }
                                else
                                {
                                    Log.Error("SendHeartNongDu" + " " + pushMessage.CtrId + "-" + i + " 改点位不存在");
                                }

                            }
                            redisdata.senddate = DateTime.Now;
                            _simpleRedis.HashDel<object>(CommonConst.Redis_IMEI_Ctr, new string[] { pushMessage.CtrId.ToString() });
                            _simpleRedis.HashAdd(CommonConst.Redis_IMEI_Ctr, pushMessage.CtrId.ToString(), redisdata);
                        }
                    }
                    else
                    {
                        Log.Error("SendHeartNongDu" + " " + pushMessage.CtrId + " 该他探测器不存在");
                    }
                }

            }
            catch (Exception ex)
            {
                _logger.LogError($"SendHeartNongDu:{ex.Message}", ex);
                throw;
            }





        }

        //public async Task SendDtcState(YunKongDtcStatePush pushMessage)
        //{
        //    try
        //    {

        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError($"SendDtcState:{ex.Message}", ex);
        //        throw;
        //    }

        //}

        public async Task SendOffLine(YunKongThirdPush pushMessage)
        {
            try
            {
                if (pushMessage.CtrId >= 15 && pushMessage.CtrId <= 20)
                {
                    var redisdata = _simpleRedis.HashGetOne<OutPutRedis>(CommonConst.Redis_IMEI_Ctr, pushMessage.CtrId.ToString());

                    for (global::System.Int32 i = 1; i <= redisdata.dtccount; i++)
                    {
                        var dtcdata = excel.Find(x => x.ID == pushMessage.CtrId + "-" + i);
                        if (dtcdata != null)
                        {
                            SendM sendM = new SendM();

                            if (dtcdata.JCZ.IsNullOrEmpty())
                                dtcdata.JCZ = "0";
                            dtcdata.JCCJSJ = GetDateTime(pushMessage.DetTime).ToString("yyyy-MM-dd HH:mm:ss");
                            dtcdata.JCSBSJ = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                            dtcdata.SBZT = "4";
                            dtcdata.TBSJ = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                            sendM.outPuts.Add(dtcdata);
                            var result = await _remoteHelper.RemotePost("iotManager/receiveNormal/statusReceive", sendM);
                            //if (dtcdata.SBZT != "4")
                            //{
                            //    dtcdata.SBZT = "4";
                            //    _simpleRedis.HashDel<object>(CommonConst.Redis_IMEI_Ctr, new string[] { pushMessage.CtrId + "-" + i });
                            //    _simpleRedis.HashAdd(CommonConst.Redis_IMEI_Ctr, pushMessage.CtrId + "-" + i, dtcdata);
                            //}
                        }
                        else
                        {
                            Log.Error("SendOffLine" + " " + pushMessage.CtrId + "-" + i + " 改点位不存在");
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"SendOffLine:{ex.Message}", ex);
                throw;
            }

        }

        public static DateTime GetDateTimeFromUnix(long timeStamp)
        {
            DateTime dtStart = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1));
            TimeSpan toNow = new TimeSpan(timeStamp * 10000000);
            return dtStart.Add(toNow);
        }

        /// <summary>
        /// 将Unix时间戳转换为本地时区的DateTime
        /// </summary>
        /// <param name="timestamp">Unix时间戳（秒/毫秒，默认秒）</param>
        /// <param name="isMilliseconds">是否为毫秒级时间戳</param>
        /// <returns>本地时区的DateTime</returns>
        /// <exception cref="ArgumentOutOfRangeException">时间戳超出范围时抛出</exception>
        public static DateTime GetDateTime(long timestamp, bool isMilliseconds = false)
        {
            // 定义Unix起始时间（UTC）
            DateTime unixStartTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            // 根据单位累加时间戳
            DateTime targetTime = isMilliseconds
                ? unixStartTime.AddMilliseconds(timestamp)
                : unixStartTime.AddSeconds(timestamp);

            // 转换为本地时区时间（兼容.NET Core/.NET 5+）
            DateTime localTime = TimeZoneInfo.ConvertTimeFromUtc(targetTime, TimeZoneInfo.Local);

            return localTime;
        }

    }
}
