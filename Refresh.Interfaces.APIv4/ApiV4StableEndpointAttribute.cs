using Bunkum.Protocols.Http;
using JetBrains.Annotations;

namespace Refresh.Interfaces.APIv3;

/// <summary>
/// Marks an endpoint whose schema (route, parameters, request/response attributes, general behaviour)
/// will no longer change until the entire API gets revised again (unless for security reasons, if there is really no way around),
/// such that clients' usage of this endpoint will break due to our supposed update.
/// </summary>
[MeansImplicitUse]
public class ApiV4StableEndpointAttribute : HttpEndpointAttribute
{
    public const string BaseRoute = "/api/v4/stable/";
    
    public string RouteWithParameters { get; }

    public ApiV4StableEndpointAttribute(string route, HttpMethods method = HttpMethods.Get, string contentType = Bunkum.Listener.Protocol.ContentType.Json)
        : base(BaseRoute + route, method, contentType)
    {
        this.RouteWithParameters = '/' + route;
    }

    public ApiV4StableEndpointAttribute(string route, string contentType, HttpMethods method = HttpMethods.Get)
        : this(route, method, contentType)
    {}
}