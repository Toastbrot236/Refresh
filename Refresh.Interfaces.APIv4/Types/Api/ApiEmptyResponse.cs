using Refresh.Interfaces.APIv4.Types.Data.Response;

namespace Refresh.Interfaces.APIv4.Types.Api;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiEmptyResponse : IApiResponse
{}