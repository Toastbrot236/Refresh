namespace Refresh.Interfaces.APIv4.Types.Data.Response.Misc;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiGameLocationResponse : IApiResponse
{
    public required int X { get; set; }
    public required int Y { get; set; }
    public static ApiGameLocationResponse FromLocation(int x, int y)
    {
        return new ApiGameLocationResponse
        {
            X = x,
            Y = y,
        };
    }
}