using Saphira.Saphi.Core.Entity.Ranking;
using System.Net;
using System.Web;

namespace Saphira.Saphi.Api.Tests;

public class SaphiApiClientTests
{
    private FakeSaphiApi _api = null!;

    [SetUp]
    public void SetUp() => _api = new FakeSaphiApi();

    [Test]
    public void ToAbsoluteUrlResolvesAPathAgainstTheSite()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_api.Client.ToAbsoluteUrl("/media/track.png"), Is.EqualTo("https://saphi.example/media/track.png"));
            Assert.That(_api.Client.ToAbsoluteUrl(null), Is.Null);
            Assert.That(_api.Client.ToAbsoluteUrl(" "), Is.Null);
        });
    }

    [Test]
    public async Task EveryRequestCarriesTheApiKeyAndAsksForJson()
    {
        await _api.Client.GetGameModesAsync();

        var request = _api.Requests.Single();

        Assert.Multiple(() =>
        {
            Assert.That(request.RequestUri!.ToString(), Is.EqualTo("https://saphi.example/api/v3/game-modes"));
            Assert.That(request.Headers.GetValues("Saphi-Api-Key"), Is.EqualTo(new[] { FakeSaphiApi.ApiKey }));
            Assert.That(request.Headers.Accept.Single().MediaType, Is.EqualTo("application/json"));
        });
    }

    [Test]
    public async Task TheQueryLeavesOutMissingValuesAndWritesBooleansInLowerCase()
    {
        await _api.Client.GetTrackAsync(7);

        var query = HttpUtility.ParseQueryString(_api.LastQuery);

        Assert.Multiple(() =>
        {
            Assert.That(query["include_standards"], Is.EqualTo("true"));
            Assert.That(query["include_downloads"], Is.EqualTo("false"));
            Assert.That(_api.Requests[^1].RequestUri!.AbsolutePath, Is.EqualTo("/api/v3/tracks/7"));
        });

        await _api.Client.GetTrackLeaderboardAsync(7, gameModeId: 1);
        query = HttpUtility.ParseQueryString(_api.LastQuery);

        Assert.Multiple(() =>
        {
            Assert.That(query["game_mode_id"], Is.EqualTo("1"));
            Assert.That(query.AllKeys, Does.Not.Contain("category_id").And.Not.Contain("page"));
        });
    }

    [Test]
    public async Task RankingsAreAskedForByCategoryNameInLowerCase()
    {
        await _api.Client.GetRankingsAsync(RankingType.Points, countries: true, categoryName: "Course");

        var query = HttpUtility.ParseQueryString(_api.LastQuery);

        Assert.Multiple(() =>
        {
            Assert.That(_api.Requests[^1].RequestUri!.AbsolutePath, Does.EndWith("/rankings/points"));
            Assert.That(query["category"], Is.EqualTo("course"));
            Assert.That(query["type"], Is.EqualTo("country"));
        });
    }

    [Test]
    public async Task ASuccessfulResponseIsCached()
    {
        await _api.Client.GetGameModesAsync();
        await _api.Client.GetGameModesAsync();

        Assert.That(_api.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ForceRefreshSkipsTheCache()
    {
        await _api.Client.GetGameModesAsync();
        await _api.Client.GetGameModesAsync(forceRefresh: true);

        Assert.That(_api.Requests, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task AFailedResponseIsNotCached()
    {
        _api.Respond = _ => FakeSaphiApi.Json("""{"error":"boom"}""", HttpStatusCode.InternalServerError);
        await _api.Client.GetGameModesAsync();
        await Task.Delay(5);

        _api.Respond = _ => FakeSaphiApi.Json("""{"data":[],"meta":{}}""");
        var result = await _api.Client.GetGameModesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_api.Requests, Has.Count.EqualTo(2));
            Assert.That(result.Success, Is.True);
        });
    }

    [Test]
    public async Task AnApiErrorCarriesItsMessageCodeAndStatus()
    {
        _api.Respond = _ => FakeSaphiApi.Json("""{"error":"Player not found","code":"NOT_FOUND"}""", HttpStatusCode.NotFound);

        var result = await _api.Client.GetPlayerProfileAsync(1);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo("Player not found"));
            Assert.That(result.ErrorCode, Is.EqualTo("NOT_FOUND"));
            Assert.That(result.IsNotFound, Is.True);
        });
    }

    [Test]
    public async Task AnErrorWithoutAJsonBodyNamesTheStatusCode()
    {
        _api.Respond = _ => new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>Bad Gateway</html>") };

        var result = await _api.Client.GetGameModesAsync();

        Assert.That(result.ErrorMessage, Is.EqualTo("Saphi API returned HTTP status code 502."));
    }

    [Test]
    public async Task RateLimitingSaysWhenToTryAgain()
    {
        _api.Respond = _ =>
        {
            var response = FakeSaphiApi.Json("{}", HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
            return response;
        };

        var result = await _api.Client.GetGameModesAsync();

        Assert.That(result.ErrorMessage, Does.Contain("rate limiting").And.Contain("30 seconds"));
    }

    [Test]
    public async Task AnUnreadableResponseIsAFailure()
    {
        _api.Respond = _ => FakeSaphiApi.Json("""{"data": "not a list"}""");

        var result = await _api.Client.GetGameModesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo("The Saphi API returned data Saphira could not read."));
        });
    }

    [Test]
    public async Task AnUnreachableApiIsAFailure()
    {
        _api.Respond = _ => throw new HttpRequestException("connection refused");

        var result = await _api.Client.GetGameModesAsync();

        Assert.That(result.ErrorMessage, Is.EqualTo("The Saphi API could not be reached."));
    }

    [Test]
    public async Task ATimeoutIsAFailure()
    {
        _api.Respond = _ => throw new TaskCanceledException();

        var result = await _api.Client.GetGameModesAsync();

        Assert.That(result.ErrorMessage, Is.EqualTo("The Saphi API did not respond in time."));
    }

    [Test]
    public async Task ListingsAreReadPageByPageAndCombined()
    {
        _api.Respond = request =>
        {
            var page = HttpUtility.ParseQueryString(request.RequestUri!.Query)["page"];
            return FakeSaphiApi.Json(page == "1"
                ? """{"data":[{"id":1,"name":"Austria"}],"meta":{"current_page":1,"total_pages":2}}"""
                : """{"data":[{"id":2,"name":"Germany"}],"meta":{"current_page":2,"total_pages":2}}""");
        };

        var result = await _api.Client.GetCountriesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_api.Requests, Has.Count.EqualTo(2));
            Assert.That(result.Response!.Data.Select(c => c.Name), Is.EqualTo(new[] { "Austria", "Germany" }));
            Assert.That(result.Response.Meta.Total, Is.EqualTo(2));
            Assert.That(result.Response.Meta.TotalPages, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task AProfileWithoutACountryIsRead()
    {
        _api.Respond = _ => FakeSaphiApi.Json("""{"data":[{"id":927,"name":"Garma","country":{"id":null,"name":null}}],"meta":{}}""");

        var result = await _api.Client.GetPlayerProfileAsync(927);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Response!.Data[0].Country!.Id, Is.Null);
        });
    }

    [Test]
    public async Task NumbersSentAsStringsAreRead()
    {
        _api.Respond = _ => FakeSaphiApi.Json("""{"data":[{"id":"3","name":"Relic Race"}],"meta":{}}""");

        var result = await _api.Client.GetGameModesAsync();

        Assert.That(result.Response!.Data[0].Id, Is.EqualTo(3));
    }

    [Test]
    public async Task CosmeticsAreReadWithWhatTheyApplyToAndTheirEffects()
    {
        _api.Respond = request => FakeSaphiApi.Json(request.RequestUri!.AbsolutePath switch
        {
            "/api/v3/skins" => """{"data":[{"id":1,"name":"Doberman Tiny","author":"Garma","author_id":3,"character_id":3,"unlockable_id":null,"thumbnail_url":"/media/thumbnails/original/skin.webp"}],"meta":{"total_pages":1}}""",
            "/api/v3/paintjobs" => """{"data":[{"id":17,"name":"Champion","author":null,"author_id":null,"kart_type_id":2,"unlockable_id":21}],"meta":{"total_pages":1}}""",
            _ => """{"data":[{"id":2,"name":"N. Verted","author":"Garma","effect":{"surface":{"type":"roll","colors":["#FF0000"],"strength":100},"marks":{"type":"none"},"impact":{"type":"sparks"}}},{"id":3,"name":"Plain","effect":null}],"meta":{"total_pages":1}}"""
        });

        var skin = (await _api.Client.GetSkinsAsync()).Response!.Data.Single();
        var paintjob = (await _api.Client.GetPaintjobsAsync()).Response!.Data.Single();
        var wheels = (await _api.Client.GetWheelsAsync()).Response!.Data;

        Assert.Multiple(() =>
        {
            Assert.That((skin.Name, skin.Author, skin.CharacterId, skin.UnlockableId), Is.EqualTo(("Doberman Tiny", "Garma", 3, (int?)null)));
            Assert.That((skin.ThumbnailUrl, paintjob.ThumbnailUrl), Is.EqualTo(("/media/thumbnails/original/skin.webp", (string?)null)));
            Assert.That((paintjob.Author, paintjob.KartTypeId, paintjob.UnlockableId), Is.EqualTo(((string?)null, 2, (int?)21)));
            Assert.That(wheels[0].Effect!.Layers.Select(l => l.Type), Is.EqualTo(new[] { "roll", "sparks" }));
            Assert.That(wheels[1].Effect, Is.Null);
        });
    }
}
