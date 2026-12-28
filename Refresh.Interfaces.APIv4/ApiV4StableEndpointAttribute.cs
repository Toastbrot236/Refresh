using Bunkum.Protocols.Http;
using JetBrains.Annotations;

namespace Refresh.Interfaces.APIv4;

[MeansImplicitUse]
public class ApiV4EndpointAttribute : HttpEndpointAttribute
{
    public const string BaseRoute = "/api/v4/";
    
    public string RouteWithParameters { get; }

    public ApiV4EndpointAttribute(string route, HttpMethods method = HttpMethods.Get, string contentType = Bunkum.Listener.Protocol.ContentType.Json)
        : base(BaseRoute + route, method, contentType)
    {
        this.RouteWithParameters = '/' + route;
    }

    public ApiV4EndpointAttribute(string route, string contentType, HttpMethods method = HttpMethods.Get)
        : this(route, method, contentType)
    {}
}