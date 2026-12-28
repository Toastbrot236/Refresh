using Bunkum.Protocols.Http;
using JetBrains.Annotations;

namespace Refresh.Interfaces.APIv3;

/// <summary>
/// Marks an endpoint whose schema (route, parameters, request/response attributes, general behaviour)
/// is still subject to change. The endpoint in its current state is in main for testing purposes (likely because it was recently introduced),
/// and requires some more feedback from clients before it can be marked as stable.
/// </summary>
[MeansImplicitUse]
public class ApiV4UnstableEndpointAttribute : HttpEndpointAttribute
{
    public const string BaseRoute = "/api/v4/unstable/";
    
    public string RouteWithParameters { get; }

    public ApiV4UnstableEndpointAttribute(string route, HttpMethods method = HttpMethods.Get, string contentType = Bunkum.Listener.Protocol.ContentType.Json)
        : base(BaseRoute + route, method, contentType)
    {
        this.RouteWithParameters = '/' + route;
    }

    public ApiV4UnstableEndpointAttribute(string route, string contentType, HttpMethods method = HttpMethods.Get)
        : this(route, method, contentType)
    {}
}