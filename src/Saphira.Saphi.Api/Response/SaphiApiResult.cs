using System.Net;

namespace Saphira.Saphi.Api.Response;

public class SaphiApiResult<T>
{
    public bool Success { get; set; }
    public T? Response { get; init; }
    public string? ErrorMessage { get; set; }

    /// <summary>The API's error code, e.g. <c>NOT_FOUND</c> or <c>INVALID_PARAMETER</c>, when it sent one.</summary>
    public string? ErrorCode { get; set; }

    public HttpStatusCode? StatusCode { get; set; }

    public bool IsNotFound => StatusCode == HttpStatusCode.NotFound;
}
