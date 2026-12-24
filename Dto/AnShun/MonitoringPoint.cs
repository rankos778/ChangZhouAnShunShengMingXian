namespace ChangZhouAnShunShengMingXian.Dto.AnShun;

/// <summary>燃气监测点，POST /open/data/v1/jcd。</summary>
public sealed class MonitoringPoint
{
    public string xzqhdm { get; set; } = "";
    public string dwmc { get; set; } = "";
    public string? ssmc { get; set; }
    public int jclx { get; set; }
    public string ssbm { get; set; } = "";
    public string? jcwz { get; set; }
    public decimal? gc { get; set; }
    public string? gcjz { get; set; }
    public string? bz { get; set; }
    public string kjxx { get; set; } = "";
    public string yskzjbz { get; set; } = "";
    public string sjtbzt { get; set; } = "I";
    public string tbsj { get; set; } = "";
}
