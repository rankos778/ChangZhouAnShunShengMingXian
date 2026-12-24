using ChangZhouAnShunShengMingXian.Dto.AnShun;
using MiniExcelLibs;
using System.Globalization;

namespace ChangZhouAnShunShengMingXian.Services;

public sealed record AnShunBaseDataBatch(
    int ProId,
    GasUser User,
    IReadOnlyList<MonitoringPoint> Points,
    IReadOnlyList<MonitoringDevice> Devices);

/// <summary>读取客户确认的三张工作表，校验必填值与跨表关联。</summary>
public static class AnShunBaseDataWorkbook
{
    private static readonly Dictionary<string, int> UserTypes = new()
    {
        ["居民"] = 1, ["非居民"] = 2
    };
    private static readonly Dictionary<string, int> NonResidentTypes = new()
    {
        ["餐饮业"] = 1, ["工业"] = 2, ["住宿业"] = 3, ["商贸服务业"] = 4,
        ["教育"] = 5, ["医疗"] = 6, ["社会保障"] = 7, ["机关事业单位"] = 8
    };
    private static readonly Dictionary<string, int> GasTypes = new()
    {
        ["天然气"] = 1, ["液化石油气"] = 2, ["其他"] = 3
    };
    private static readonly Dictionary<string, int> MonitorTypes = new()
    {
        ["管网"] = 1, ["厂站"] = 2, ["居民用户"] = 3, ["非居民用户"] = 4
    };
    private static readonly Dictionary<string, int> DeviceClasses = new()
    {
        ["建成区域"] = 1, ["建成区域且三重一大区域"] = 2,
        ["三重一大区域"] = 3, ["其他区域"] = 9
    };
    private static readonly Dictionary<string, int> DeviceStates = new()
    {
        ["未使用"] = 1, ["正常"] = 2, ["试运行"] = 3,
        ["故障"] = 4, ["维修"] = 5, ["报废"] = 6
    };
    private static readonly Dictionary<string, string> DeviceTypes = new()
    {
        ["可燃气体探测器"] = "RQ01", ["燃气压力设备"] = "RQ02",
        ["流量计"] = "RQ03", ["温度传感器"] = "RQ04", ["液位传感器"] = "RQ05",
        ["压力温度二合一"] = "RQ07", ["位移监测设备"] = "RQ08", ["电位监测设备"] = "RQ09"
    };
    private static readonly Dictionary<string, string> Indicators = new()
    {
        ["可燃气体浓度"] = "RQ0101", ["燃气压力"] = "RQ0201", ["流量"] = "RQ0301",
        ["温度"] = "RQ0401", ["液位"] = "RQ0501", ["二合一压力"] = "RQ0701",
        ["二合一温度"] = "RQ0702", ["位移"] = "RQ0801", ["电位"] = "RQ0901"
    };

    public static IReadOnlyList<AnShunBaseDataBatch> Load(string path, IReadOnlySet<int> targetProIds)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("找不到安顺基础数据工作簿。", path);
        var users = ReadSheet(path, "燃气用户_204项目", targetProIds)
            .Select(row => (ProId: ProId(row), Data: ReadUser(row))).ToList();
        var points = ReadSheet(path, "监测点_控制器", targetProIds)
            .Select(row => (ProId: ProId(row), Data: ReadPoint(row))).ToList();
        var devices = ReadSheet(path, "监测设备_探测器", targetProIds)
            .Select(row => (ProId: ProId(row), Data: ReadDevice(row))).ToList();

        if (users.Count != targetProIds.Count || users.Select(x => x.ProId).Distinct().Count() != users.Count)
            throw new InvalidDataException("燃气用户工作表与待发送 ProID 不一致。 ");
        if (points.Select(x => x.Data.yskzjbz).Distinct().Count() != points.Count ||
            devices.Select(x => x.Data.yskzjbz).Distinct().Count() != devices.Count)
            throw new InvalidDataException("点位或设备原始库主键标志重复。 ");

        var batches = new List<AnShunBaseDataBatch>();
        foreach (var userRow in users.OrderBy(x => x.ProId))
        {
            var proId = userRow.ProId;
            var user = userRow.Data;
            if (user.yskzjbz != $"shiny-{proId}")
                throw new InvalidDataException($"ProID={proId} 的用户标识与约定不符。 ");
            var projectPoints = points.Where(x => x.ProId == proId).Select(x => x.Data)
                .OrderBy(x => x.yskzjbz).ToList();
            var pointKeys = projectPoints.Select(x => x.yskzjbz).ToHashSet();
            var projectDevices = devices.Where(x => x.ProId == proId).Select(x => x.Data)
                .OrderBy(x => x.yskzjbz).ToList();
            if (projectPoints.Count == 0 || projectDevices.Count == 0 ||
                projectPoints.Any(x => x.ssbm != user.yskzjbz) ||
                projectDevices.Any(x => !pointKeys.Contains(x.dwbsm)))
                throw new InvalidDataException($"ProID={proId} 缺少点位/设备，或跨表标识无法关联。 ");
            batches.Add(new AnShunBaseDataBatch(proId, user, projectPoints, projectDevices));
        }
        return batches;
    }

    private static IEnumerable<IDictionary<string, object>> ReadSheet(
        string path, string sheetName, IReadOnlySet<int> targetProIds)
    {
        foreach (var item in MiniExcel.Query(path, sheetName: sheetName, useHeaderRow: true))
        {
            var row = (IDictionary<string, object>)item;
            if (targetProIds.Contains(ProId(row))) yield return row;
        }
    }

    private static GasUser ReadUser(IDictionary<string, object> row)
    {
        var userType = Code(row, "用户类型", UserTypes);
        return new GasUser
        {
            xzqhdm = Required(row, "行政区划代码"), ssqy = Required(row, "所属企业"),
            yhlx = userType,
            fjmyhlx = userType == 2 ? Code(row, "非居民用户类型", NonResidentTypes) : null,
            yhxx = Required(row, "用户信息"), xxdz = Required(row, "详细地址"),
            qyrq = Required(row, "启用日期"), qyzl = Code(row, "气源种类", GasTypes),
            gqdw = Required(row, "供气单位"),
            sfzdyqcs = YesNo(row, "是否重点用气场所"),
            bjq = Optional(row, "报警器") is null ? null : Text(row, "报警器") switch
            {
                "家用报警器" => 1, "商用报警器" => 2,
                _ => throw new InvalidDataException("报警器类型无效。")
            },
            sfyqdzz = YesNo(row, "是否有切断装置"),
            jmyhs = userType == 1 ? Number(row, "居民用户数") : null,
            yskzjbz = Required(row, "原始库主键标志"),
            sjtbzt = SyncState(row)
        };
    }

    private static MonitoringPoint ReadPoint(IDictionary<string, object> row) => new()
    {
        xzqhdm = Required(row, "行政区划代码"),
        dwmc = Required(row, "点位名称"),
        jclx = Code(row, "监测类型", MonitorTypes),
        ssbm = Required(row, "设施编码"),
        jcwz = Optional(row, "监测位置"),
        kjxx = Required(row, "空间信息"),
        yskzjbz = Required(row, "原始库主键标志"),
        sjtbzt = SyncState(row)
    };

    private static MonitoringDevice ReadDevice(IDictionary<string, object> row) => new()
    {
        dwbsm = Required(row, "点位标识码"),
        sblx = Code(row, "设备类型", DeviceTypes),
        sbmc = Required(row, "设备名称"),
        ssfl = Code(row, "所属分类", DeviceClasses),
        sbxh = Optional(row, "设备型号"),
        jczb = Code(row, "监测指标", Indicators),
        cjpl = Required(row, "采集频率（分钟）"),
        scpl = Required(row, "上传频率（分钟）"),
        sbzt = Code(row, "设备状态", DeviceStates),
        csmc = Optional(row, "厂商名称"),
        azrq = Optional(row, "安装日期"),
        azwhdw = Optional(row, "安装维护单位"),
        gdfs = Optional(row, "供电方式"),
        yskzjbz = Required(row, "原始库主键标志"),
        sjtbzt = SyncState(row)
    };

    private static int ProId(IDictionary<string, object> row) => Number(row, "ProID");
    private static string Text(IDictionary<string, object> row, string field) =>
        row.TryGetValue(field, out var value) ? Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim() ?? "" : "";
    private static string Required(IDictionary<string, object> row, string field) =>
        !string.IsNullOrWhiteSpace(Text(row, field)) ? Text(row, field)
            : throw new InvalidDataException($"Excel 字段“{field}”未填写。 ");
    private static string? Optional(IDictionary<string, object> row, string field) =>
        string.IsNullOrWhiteSpace(Text(row, field)) ? null : Text(row, field);
    private static int Number(IDictionary<string, object> row, string field) =>
        int.TryParse(Required(row, field), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number : throw new InvalidDataException($"Excel 字段“{field}”不是整数。 ");
    private static int Code(IDictionary<string, object> row, string field, IReadOnlyDictionary<string, int> codes) =>
        codes.TryGetValue(Required(row, field), out var value) ? value
            : throw new InvalidDataException($"Excel 字段“{field}”不是有效选项。 ");
    private static string Code(IDictionary<string, object> row, string field, IReadOnlyDictionary<string, string> codes) =>
        codes.TryGetValue(Required(row, field), out var value) ? value
            : throw new InvalidDataException($"Excel 字段“{field}”不是有效选项。 ");
    private static int YesNo(IDictionary<string, object> row, string field) =>
        Required(row, field) switch
        {
            "是" => 1, "否" => 0,
            _ => throw new InvalidDataException($"Excel 字段“{field}”不是是/否。")
        };
    private static string SyncState(IDictionary<string, object> row) =>
        Required(row, "数据同步状态") switch
        {
            "新增" => "I", "更新" => "U", "删除" => "D",
            _ => throw new InvalidDataException("数据同步状态无效。")
        };
}
