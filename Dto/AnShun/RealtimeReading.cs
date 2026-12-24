using System.Text.Json.Serialization;

namespace ChangZhouAnShunShengMingXian.Dto.AnShun;

/// <summary>燃气实时监测数据，POST /open/data/v1/ssjcAs。</summary>
public sealed class RealtimeReading
{
    [JsonPropertyName("bsm")]
    public string BSM { get; set; } = "";
    [JsonPropertyName("sbbsm")]
    public string SBBSM { get; set; } = "";
    [JsonPropertyName("dwbsm")]
    public string DWBSM { get; set; } = "";
    [JsonPropertyName("jczb")]
    public string JCZB { get; set; } = "";
    [JsonPropertyName("jcz")]
    public decimal JCZ { get; set; }
    [JsonPropertyName("jczdw")]
    public string JCZDW { get; set; } = "";
    [JsonPropertyName("jccjsj")]
    public string JCCJSJ { get; set; } = "";
    [JsonPropertyName("jcsbsj")]
    public string JCSBSJ { get; set; } = "";
    [JsonPropertyName("sbzt")]
    public int SBZT { get; set; }
    [JsonPropertyName("bz")]
    public string? BZ { get; set; }
    [JsonPropertyName("yskzjbz")]
    public string YSKZJBZ { get; set; } = "";
    [JsonPropertyName("sjtbzt")]
    public string SJTBZT { get; set; } = "I";
    [JsonPropertyName("tbsj")]
    public string TBSJ { get; set; } = "";
}
