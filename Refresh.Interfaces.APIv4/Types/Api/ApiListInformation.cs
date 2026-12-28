namespace Refresh.Interfaces.APIv4.Types.Api;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiListInformation
{
    public int NextPageIndex { get; set; }
    public int TotalItems { get; set; }
}