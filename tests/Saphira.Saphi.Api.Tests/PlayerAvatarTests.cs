using Moq;
using Saphira.Saphi.Api.Response;
using Saphira.Saphi.Core.Entity.User;

namespace Saphira.Saphi.Api.Tests;

public class PlayerAvatarTests
{
    private Mock<ISaphiApiClient> _client = null!;

    [SetUp]
    public void SetUp()
    {
        _client = new Mock<ISaphiApiClient>();
        _client.Setup(c => c.ToAbsoluteUrl(It.IsAny<string?>()))
            .Returns((string? path) => string.IsNullOrWhiteSpace(path) ? null : $"https://saphi.example{path}");
    }

    [Test]
    public void ResolveUsesTheProfilePicture()
    {
        var avatar = new PlayerAvatar(_client.Object);

        Assert.That(avatar.Resolve(5, "/avatars/5.png"), Is.EqualTo("https://saphi.example/avatars/5.png"));
    }

    [Test]
    public void ResolveFallsBackToADefaultAvatar()
    {
        var avatar = new PlayerAvatar(_client.Object);

        Assert.That(avatar.Resolve(5, null), Is.EqualTo(PlayerAvatar.Default(5)));
    }

    [TestCase(0, 0)]
    [TestCase(5, 5)]
    [TestCase(6, 0)]
    [TestCase(927, 3)]
    [TestCase(-7, 1)]
    public void TheDefaultAvatarIsPickedFromThePlayerId(int playerId, int expectedAvatar)
    {
        Assert.That(PlayerAvatar.Default(playerId), Is.EqualTo($"https://cdn.discordapp.com/embed/avatars/{expectedAvatar}.png"));
    }

    [Test]
    public void NeighbouringPlayersGetDifferentDefaults()
    {
        Assert.That(PlayerAvatar.Default(10), Is.Not.EqualTo(PlayerAvatar.Default(11)));
    }

    [Test]
    public async Task GetUrlAsyncLooksUpTheProfile()
    {
        var response = new SaphiApiResponse<UserProfile, ScopedMeta> { Data = [new UserProfile { Id = 5, AvatarUrl = "/avatars/5.png" }] };
        _client.Setup(c => c.GetPlayerProfileAsync(5, null, null, false))
            .ReturnsAsync(new SaphiApiResult<SaphiApiResponse<UserProfile, ScopedMeta>> { Success = true, Response = response });

        var url = await new PlayerAvatar(_client.Object).GetUrlAsync(5);

        Assert.That(url, Is.EqualTo("https://saphi.example/avatars/5.png"));
    }

    [Test]
    public async Task GetUrlAsyncFallsBackWhenTheProfileCannotBeLoaded()
    {
        _client.Setup(c => c.GetPlayerProfileAsync(5, null, null, false))
            .ReturnsAsync(new SaphiApiResult<SaphiApiResponse<UserProfile, ScopedMeta>> { Success = false });

        var url = await new PlayerAvatar(_client.Object).GetUrlAsync(5);

        Assert.That(url, Is.EqualTo(PlayerAvatar.Default(5)));
    }
}
