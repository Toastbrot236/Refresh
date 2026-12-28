using System.Net;
using Bunkum.Core.Responses;
using Refresh.Core.Types.Data;
using Refresh.Database;
using Refresh.Interfaces.APIv4.Types.Data.Response;

namespace Refresh.Interfaces.APIv4.Types.Api;

/// <summary>
/// A response from the API.
/// </summary>
[JsonObject(MemberSerialization.OptIn, ItemNullValueHandling = NullValueHandling.Ignore, NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiResponse<TData> : IHasResponseCode where TData : class
{
    public static ApiResponse<ApiEmptyResponse> FromError(HttpStatusCode status, string errorMessage)
    {
        return new()
        {
            Success = false,
            StatusCode = status,
            StatusMessage = status.ToString(),
            ResultMessage = errorMessage,
        };
    }

    public static ApiResponse<ApiEmptyResponse> FromEmpty(HttpStatusCode status = OK, string? resultMessage = null)
    {
        return new()
        {
            Success = true,
            StatusCode = status,
            StatusMessage = status.ToString(),
            ResultMessage = resultMessage,
        };
    }

    public static ApiResponse<TData> FromObject(TData? data, HttpStatusCode status = OK, string? resultMessage = null, ApiSerializationContext? serializationContext = null)
    {
        return new()
        {
            Success = true,
            Data = data,
            ListInfo = null,
            StatusCode = status,
            StatusMessage = status.ToString(),
            ResultMessage = resultMessage,
            Dependencies = ApiResponseDependencies.FromContext(serializationContext),
        };
    }

    public ApiResponse<TNewObject> FromConvertable<TNewObject, TOldObject>(TOldObject data, DataContext dataContext, HttpStatusCode status = OK, string? resultMessage = null)
        where TNewObject : class, IApiResponse, IApiConvertableFrom<TNewObject, TOldObject>
        where TOldObject : class
    {
        ApiSerializationContext serializationContext = new();
        TNewObject? dataResponse = TNewObject.FromOld(data, dataContext, serializationContext);

        return new()
        {
            Success = true,
            Data = dataResponse,
            ListInfo = null,
            StatusCode = status,
            StatusMessage = status.ToString(),
            ResultMessage = resultMessage,
            Dependencies = ApiResponseDependencies.FromContext(serializationContext),
        };
    }

    public static ApiResponse<List<TNewObject>> FromList<TNewObject, TOldObject>(DatabaseList<TOldObject> list, DataContext dataContext, HttpStatusCode status = OK, string? resultMessage = null)
        where TNewObject : class, IApiConvertableFrom<TNewObject, TOldObject>
        where TOldObject : class
    {
        ApiSerializationContext serializationContext = new();
        List<TNewObject> listResponse = TNewObject.FromOldList(list.Items, dataContext, serializationContext).ToList();

        return new()
        {
            Success = true,
            Data = listResponse,
            ListInfo = new()
            {
                TotalItems = list.TotalItems,
                NextPageIndex = list.NextPageIndex,
            },
            StatusCode = status,
            StatusMessage = status.ToString(),
            ResultMessage = resultMessage,
            Dependencies = ApiResponseDependencies.FromContext(serializationContext),
        };
    }
    
    [JsonProperty("success")] public bool Success { get; private init; } = true;
    [JsonProperty("statusCode")] public HttpStatusCode StatusCode { get; private set; } = OK;

    /// <summary>
    /// The same as StatusCode but serialized as string, because some proxies like to interfere with this (and some clients don't offer these)...
    /// </summary>
    [JsonProperty("statusMessage")] public string StatusMessage { get; private set; } = OK.ToString();

    [JsonProperty("data")] public TData? Data { get; private init; }
    [JsonProperty("listInfo")] public ApiListInformation? ListInfo { get; private init; }
    [JsonProperty("dependencies")] public ApiResponseDependencies? Dependencies { get; private init; }

    /// <summary>
    /// If unsuccessful, this is the error message. If successful, this is an optional message to show some details about success.
    /// </summary>
    [JsonProperty("resultMessage")] public string? ResultMessage { get; private init; }
}