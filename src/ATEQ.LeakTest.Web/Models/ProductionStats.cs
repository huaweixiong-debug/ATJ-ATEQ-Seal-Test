namespace ATEQ.LeakTest.Web.Models;

public class ProductionStats
{
    public string Id { get; set; } = "global";
    public int TotalCount { get; set; }
    public int OkCount { get; set; }
    public int NgCount { get; set; }
    public string UpdatedAt { get; set; } = string.Empty;
}
