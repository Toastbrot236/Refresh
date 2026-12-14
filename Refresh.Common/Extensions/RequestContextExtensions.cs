using System.Net;
using Bunkum.Core;
using JetBrains.Annotations;

namespace Refresh.Common.Extensions;

public static class RequestContextExtensions
{
    [Pure]
    public static (int, int) GetPageData(this RequestContext context, int maxCount = 100)
    {
        bool api = context.IsApi();
        return context.GetPageData(context.QueryString[api ? "skip" : "pageStart"], context.QueryString[api ? "count" : "pageSize"], maxCount);
    }

    public static (int, int) GetPageData(this RequestContext context, string? skipStr, string? countStr, int maxCount = 100)
    {
        bool parsed = int.TryParse(skipStr, out int skip);
        if (parsed) skip--; // If we parsed, subtract the number of items to skip by one to prevent an off-by-one.
        
        parsed = int.TryParse(countStr, out int count);
        if (!parsed) count = 20; // Default items in a page
        
        count = Math.Clamp(count, 0, maxCount);
        skip = Math.Max(0, skip);

        return (skip, count);
    }

    [Pure]
    public static bool IsPSP(this RequestContext context) => context.RequestHeaders.Get("User-Agent") == "LBPPSP CLIENT";

    [Pure]
    public static bool IsApi(this RequestContext context) => context.Url.AbsolutePath.StartsWith("/api/");

    [Pure]
    public static string RemoteIp(this RequestContext context) => ((IPEndPoint)context.RemoteEndpoint).Address.ToString();
}