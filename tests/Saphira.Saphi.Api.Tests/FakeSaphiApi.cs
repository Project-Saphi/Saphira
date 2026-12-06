using Microsoft.Extensions.Caching.Memory;
using Moq;
using Moq.Protected;
using Saphira.Core;
using Saphira.Core.Extensions.Caching;
using Saphira.Core.Logging;
using System.Net;
using System.Text;

namespace Saphira.Saphi.Api.Tests;

/// <summary>
/// A <see cref="SaphiApiClient"/> whose HTTP calls go to a mocked handler: it records every request and answers
/// with whatever <see cref="Respond"/> returns for it.
/// </summary>
public class FakeSaphiApi
{
    public const string BaseUrl = "https://saphi.example/";
    public const string ApiKey = "test-key";

    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>The answer to a request; a successful empty listing unless a test sets it.</summary>
    public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } = _ => Json("""{"data":[],"meta":{}}""");

    public SaphiApiClient Client { get; }

    public FakeSaphiApi()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage request, CancellationToken _) =>
            {
                Requests.Add(request);
                return Respond(request);
            });

        var configuration = new Configuration { SaphiApi = { BaseUrl = BaseUrl, ApiKey = ApiKey } };

        Client = new SaphiApiClient(
            new HttpClient(handler.Object),
            configuration,
            new MemoryCache(new MemoryCacheOptions()),
            new CacheInvalidationService(),
            new Mock<IMessageLogger>().Object);
    }

    /// <summary>The query of the last request, e.g. <c>category=course</c>.</summary>
    public string LastQuery => Requests[^1].RequestUri!.Query;

    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
