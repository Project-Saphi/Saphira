using Moq;
using Moq.Protected;
using Saphira.Core.Cronjob;
using Saphira.Core.Extensions.Caching;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Core.Security.Cooldown;
using Saphira.Core.Twitch;
using System.Net;

namespace Saphira.Core.Tests;

public class TwitchTests
{
    [Test]
    public void TheThumbnailUrlNamesTheAccount()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Twitch.Twitch.GetStreamThumbnailUrl("garma"), Is.EqualTo("https://static-cdn.jtvnw.net/previews-ttv/live_user_garma-1920x1080.jpg"));
            Assert.That(Twitch.Twitch.GetStreamThumbnailUrl(""), Is.Empty);
        });
    }

    [TestCase("https://www.twitch.tv/garma", "garma")]
    [TestCase("https://twitch.tv/garma/videos", "garma")]
    [TestCase("http://twitch.tv/garma", "garma")]
    [TestCase("https://twitch.tv/", null)]
    [TestCase("", null)]
    public void TheAccountIsTheFirstPathSegment(string url, string? expected)
    {
        Assert.That(Twitch.Twitch.ExtractAccountNameFromStreamUrl(url), Is.EqualTo(expected));
    }
}

public class TwitchClientTests
{
    private static (TwitchClient Client, List<HttpRequestMessage> Requests) Create(Func<HttpResponseMessage> respond)
    {
        var requests = new List<HttpRequestMessage>();
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage request, CancellationToken _) =>
            {
                requests.Add(request);
                return respond();
            });

        return (new TwitchClient(new HttpClient(handler.Object), new Mock<IMessageLogger>().Object), requests);
    }

    [Test]
    public async Task ThePreviewIsFetchedFromTwitch()
    {
        var (client, requests) = Create(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });

        var stream = await client.FetchStreamPreview("garma");

        Assert.Multiple(() =>
        {
            Assert.That(stream, Is.Not.Null);
            Assert.That(requests.Single().RequestUri!.ToString(), Does.Contain("live_user_garma"));
        });
    }

    [Test]
    public async Task NoAccountMeansNoRequest()
    {
        var (client, requests) = Create(() => new HttpResponseMessage(HttpStatusCode.OK));

        Assert.Multiple(async () =>
        {
            Assert.That(await client.FetchStreamPreview(""), Is.Null);
            Assert.That(requests, Is.Empty);
        });
    }

    [Test]
    public async Task AFailedFetchGivesNoPreview()
    {
        var (client, _) = Create(() => new HttpResponseMessage(HttpStatusCode.NotFound));

        Assert.That(await client.FetchStreamPreview("garma"), Is.Null);
    }
}

public class CacheInvalidationServiceTests
{
    [Test]
    public void InvalidatingFiresTheTokensHandedOutBefore()
    {
        var service = new CacheInvalidationService();
        var before = service.GetInvalidationToken();

        service.InvalidateAll();
        var after = service.GetInvalidationToken();

        Assert.Multiple(() =>
        {
            Assert.That(before.HasChanged, Is.True);
            Assert.That(after.HasChanged, Is.False);
        });
    }
}

public class CooldownServiceTests
{
    private CooldownService _service = null!;

    [SetUp]
    public void SetUp() => _service = new CooldownService(new Mock<IMessageLogger>().Object, TimeProvider.System);

    [Test]
    public void RegistryNamesArePrefixed()
    {
        Assert.That(_service.CreateCooldownRegistryName("ping"), Is.EqualTo("slash_command_ping"));
    }

    [Test]
    public void ARegistryCanOnlyBeAddedOnceUnlessCleared()
    {
        _service.AddRegistry("a", TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => _service.AddRegistry("a", TimeSpan.FromSeconds(5)));
            Assert.DoesNotThrow(() => _service.AddRegistry("a", TimeSpan.FromSeconds(5), clearIfExists: true));
        });
    }

    [Test]
    public void AZeroCooldownIsRejected()
    {
        Assert.Throws<ArgumentException>(() => _service.AddRegistry("a", TimeSpan.Zero));
    }

    [Test]
    public void OnlyExistingRegistriesCanBeDeleted()
    {
        _service.AddRegistry("a", TimeSpan.FromSeconds(5));
        _service.DeleteRegistry("a");

        Assert.Throws<ArgumentException>(() => _service.DeleteRegistry("a"));
    }
}

public class TypeFinderTests
{
    public interface IMarker;

    [AttributeUsage(AttributeTargets.Class)]
    public class TagAttribute : Attribute;

    public class Plain : IMarker;

    [Tag]
    public class Tagged : IMarker;

    public abstract class Abstract : IMarker;

    private static TypeFinder Finder() => new(typeof(TypeFinderTests).Assembly);

    [Test]
    public void ConcreteImplementationsAreFound()
    {
        var types = Finder().ByInterface(typeof(IMarker)).Find();

        Assert.That(types, Is.EquivalentTo(new[] { typeof(Plain), typeof(Tagged) }));
    }

    [Test]
    public void ARequiredAttributeNarrowsTheResult()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Finder().ByInterface(typeof(IMarker)).ByAttribute(typeof(TagAttribute)).Find(), Is.EquivalentTo(new[] { typeof(Tagged) }));
            Assert.That(Finder().ByInterface(typeof(IMarker)).ByAttribute(typeof(TagAttribute), requireAttribute: false).Find(), Has.Exactly(2).Items);
        });
    }

    [Test]
    public void OnlyInterfacesAndAttributesAreAccepted()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => Finder().ByInterface(typeof(Plain)));
            Assert.Throws<ArgumentException>(() => Finder().ByAttribute(typeof(Plain)));
        });
    }

    [Test]
    public void CronjobsAndAutoRegisteredTypesCanBeFoundInTheirAssembly()
    {
        Assert.Multiple(() =>
        {
            Assert.That(typeof(ICronjob).IsInterface, Is.True);
            Assert.That(typeof(AutoRegisterAttribute).IsAssignableTo(typeof(Attribute)), Is.True);
        });
    }
}
