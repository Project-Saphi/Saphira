using Saphira.Saphi.Api.Response;

namespace Saphira.Saphi.Api.Tests;

/// <summary>Canned results for a mocked <see cref="ISaphiApiClient"/>.</summary>
public static class ApiResults
{
    public static SaphiApiResult<SaphiApiResponse<T>> Ok<T>(params T[] items) =>
        new() { Success = true, Response = new SaphiApiResponse<T> { Data = [.. items] } };

    public static SaphiApiResult<SaphiApiResponse<T>> Failed<T>(string message = "boom") =>
        new() { Success = false, ErrorMessage = message };
}
