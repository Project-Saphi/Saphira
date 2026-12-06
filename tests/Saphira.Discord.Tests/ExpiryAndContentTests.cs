using Discord;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;

namespace Saphira.Discord.Tests;

public class PaginationExpiryTests
{
    private static readonly Configuration Configuration = new() { Pagination = { Timeout = TimeSpan.FromMinutes(3) } };

    [Test]
    public async Task ACardsControlsStopWorkingAfterTheTimeout()
    {
        var time = new FakeTimeProvider();
        var handler = new PaginationComponentHandler(new Mock<IMessageLogger>().Object, time, Configuration);

        var card = await new PaginatedCardBuilder<int>(handler)
            .WithItems([1, 2, 3])
            .WithEmbedRenderer(_ => new EmbedBuilder())
            .BuildAsync();

        time.Advance(Configuration.Pagination.Timeout - TimeSpan.FromSeconds(1));
        Assert.That(handler.IsRegistered(card.Id), Is.True);

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.That(() => handler.IsRegistered(card.Id), Is.False.After(2000, 10));
    }

    [Test]
    public async Task AnUnregisteredCardStaysGone()
    {
        var time = new FakeTimeProvider();
        var handler = new PaginationComponentHandler(new Mock<IMessageLogger>().Object, time, Configuration);

        var card = await new PaginatedCardBuilder<int>(handler)
            .WithItems([1])
            .WithEmbedRenderer(_ => new EmbedBuilder())
            .BuildAsync();

        handler.UnregisterPagination(card.Id);
        time.Advance(Configuration.Pagination.Timeout);

        Assert.That(handler.IsRegistered(card.Id), Is.False);
    }
}

public class RestrictedMessageTests
{
    private static IMessage Message(string content, int attachments = 0, int embeds = 0)
    {
        var message = new Mock<IMessage>();
        message.SetupGet(m => m.Content).Returns(content);
        message.SetupGet(m => m.Attachments).Returns([.. Enumerable.Range(0, attachments).Select(_ => new Mock<IAttachment>().Object)]);
        message.SetupGet(m => m.Embeds).Returns([.. Enumerable.Range(0, embeds).Select(_ => new Mock<IEmbed>().Object)]);
        return message.Object;
    }

    [Test]
    public void LinksAttachmentsAndEmbedsAreRestricted()
    {
        var detector = new RestrictedContentDetector();

        Assert.Multiple(() =>
        {
            Assert.That(detector.MessageContainsRestrictedContent(Message("hi")), Is.False);
            Assert.That(detector.MessageContainsRestrictedContent(Message("see https://x.example")), Is.True);
            Assert.That(detector.MessageContainsRestrictedContent(Message("look", attachments: 1)), Is.True);
            Assert.That(detector.MessageContainsRestrictedContent(Message("look", embeds: 1)), Is.True);
        });
    }
}
