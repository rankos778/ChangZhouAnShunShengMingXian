namespace ChangZhouAnShunShengMingXian.Dto.AnShun;

/// <summary>燃气监测设备，POST /open/data/v1/jcsb。</summary>
public sealed record MonitoringDevice
{
    public string dwbsm { get; set; } = "";
    public string sblx { get; set; } = "";
    public string sbmc { get; set; } = "";
    public int ssfl { get; set; }
    public string? sbxh { get; set; }
    public int? jcdx { get; set; }
    public string? jcdxbsm { get; set; }
    public string jczb { get; set; } = "";
    public string cjpl { get; set; } = "";
    public string scpl { get; set; } = "";
    public int sbzt { get; set; }
    public string? csmc { get; set; }
    public decimal? xdgd { get; set; }
    public string? azrq { get; set; }
    public string? azwhdw { get; set; }
    public string? gdfs { get; set; }
    public string? bz { get; set; }
    public string yskzjbz { get; set; } = "";
    public string sjtbzt { get; set; } = "I";
    public string tbsj { get; set; } = "";
}
