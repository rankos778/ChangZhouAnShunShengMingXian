namespace ChangZhouAnShunShengMingXian.Dto.AnShun;

/// <summary>燃气用户，POST /open/data/v1/rqyh。</summary>
public sealed class GasUser
{
    public string xzqhdm { get; set; } = "";
    public string ssqy { get; set; } = "";
    public int yhlx { get; set; }
    public int? fjmyhlx { get; set; }
    public string yhxx { get; set; } = "";
    public string xxdz { get; set; } = "";
    public string qyrq { get; set; } = "";
    public int qyzl { get; set; }
    public int? yhqpzl { get; set; }
    public int? yhqcps { get; set; }
    public decimal? yqgm { get; set; }
    public string gqdw { get; set; } = "";
    public int sfzdyqcs { get; set; }
    public int? bjq { get; set; }
    public int sfyqdzz { get; set; }
    public int? jmyhs { get; set; }
    public string? bz { get; set; }
    public string yskzjbz { get; set; } = "";
    public string sjtbzt { get; set; } = "I";
    public string tbsj { get; set; } = "";
}
