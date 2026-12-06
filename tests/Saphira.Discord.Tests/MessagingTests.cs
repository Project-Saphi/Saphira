using Discord;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Tests;

public class EmbedLayoutTests
{
    [Test]
    public void ColumnJoinsLines()
    {
        Assert.That(EmbedLayout.Column(["a", "b"]), Is.EqualTo("a\nb"));
    }

    [Test]
    public void AnEmptyColumnIsInvisible()
    {
        Assert.That(EmbedLayout.Column([]), Is.EqualTo(EmbedLayout.Invisible));
    }

    [Test]
    public void AColumnStaysWithinTheFieldLimitAndKeepsWholeLines()
    {
        var lines = Enumerable.Range(0, 100).Select(i => $"line {i:D3} {new string('x', 20)}").ToList();

        var column = EmbedLayout.Column(lines);

        Assert.Multiple(() =>
        {
            Assert.That(column.Length, Is.LessThanOrEqualTo(EmbedFieldBuilder.MaxFieldValueLength));
            Assert.That(column, Does.EndWith("\n…"));
            Assert.That(column.Split('\n').SkipLast(1), Is.All.Length.EqualTo(lines[0].Length));
        });
    }

    [Test]
    public void TwoColumnsSplitTheLinesWithTheLeftHalfLarger()
    {
        var embed = new EmbedBuilder().WithTwoColumns("Heading", ["1", "2", "3"]);

        Assert.Multiple(() =>
        {
            Assert.That(embed.Fields, Has.Count.EqualTo(2));
            Assert.That(embed.Fields[0].Name, Is.EqualTo("Heading"));
            Assert.That(embed.Fields[0].Value, Is.EqualTo("1\n2"));
            Assert.That(embed.Fields[1].Name, Is.EqualTo(EmbedLayout.Invisible));
            Assert.That(embed.Fields[1].Value, Is.EqualTo("3"));
            Assert.That(embed.Fields, Is.All.Property(nameof(EmbedFieldBuilder.IsInline)).True);
        });
    }

    [Test]
    public void TwoColumnsWithASpacerTakeThreeFields()
    {
        var embed = new EmbedBuilder().WithTwoColumns("Heading", ["1", "2"], spacer: true);

        Assert.Multiple(() =>
        {
            Assert.That(embed.Fields, Has.Count.EqualTo(3));
            Assert.That(embed.Fields[1].Value, Is.EqualTo(EmbedLayout.Invisible));
        });
    }

    [Test]
    public void AnEmptyLineIsAFullWidthInvisibleField()
    {
        var field = new EmbedBuilder().WithEmptyLine().Fields.Single();

        Assert.Multiple(() =>
        {
            Assert.That(field.IsInline, Is.False);
            Assert.That(field.Name, Is.EqualTo(EmbedLayout.Invisible));
        });
    }
}

public class MessageTextFormatTests
{
    [Test]
    public void LinkMasksTheUrl()
    {
        Assert.That(MessageTextFormat.Link("Saphi", "https://saphi.example"), Is.EqualTo("[Saphi](https://saphi.example)"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void LinkWithoutAUrlIsJustTheText(string? url)
    {
        Assert.That(MessageTextFormat.Link("Saphi", url), Is.EqualTo("Saphi"));
    }

    [Test]
    public void CodeBlockNamesItsLanguage()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MessageTextFormat.CodeBlock("x"), Is.EqualTo("```\nx\n```"));
            Assert.That(MessageTextFormat.CodeBlock("x", "cs"), Is.EqualTo("```cs\nx\n```"));
        });
    }

    [Test]
    public void MentionsAndTimestampsUseDiscordsSyntax()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MessageTextFormat.Mention(1), Is.EqualTo("<@1>"));
            Assert.That(MessageTextFormat.MentionChannel(2), Is.EqualTo("<#2>"));
            Assert.That(MessageTextFormat.MentionRole(3), Is.EqualTo("<@&3>"));
            Assert.That(MessageTextFormat.RelativeTime(DateTimeOffset.FromUnixTimeSeconds(60)), Is.EqualTo("<t:60:R>"));
            Assert.That(MessageTextFormat.ShortDate(DateTimeOffset.FromUnixTimeSeconds(60)), Is.EqualTo("<t:60:d>"));
        });
    }

    [Test]
    public void ListsPrefixEveryItem()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MessageTextFormat.BulletList("a", "b"), Is.EqualTo("- a\n- b"));
            Assert.That(MessageTextFormat.NumberedList("a", "b"), Is.EqualTo("1. a\n2. b"));
        });
    }
}

public class InviteLinkDetectorTests
{
    private readonly InviteLinkDetector _detector = new();

    [TestCase("join discord.gg/abc123")]
    [TestCase("https://discord.gg/abc123")]
    [TestCase("http://www.discord.io/xyz")]
    [TestCase("https://discordapp.com/invite/abc")]
    [TestCase("DISCORD.GG/ABC")]
    public void InvitesAreFound(string text)
    {
        Assert.That(_detector.MessageContainsInviteLink(text), Is.True);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("I love discord")]
    [TestCase("https://saphi.example/discord")]
    [TestCase("discord.gg/")]
    public void OtherTextIsNoInvite(string text)
    {
        Assert.That(_detector.MessageContainsInviteLink(text), Is.False);
    }
}

public class RestrictedContentDetectorTests
{
    private readonly RestrictedContentDetector _detector = new();

    [TestCase("see https://example.com")]
    [TestCase("see http://example.com")]
    [TestCase("WWW.example.com")]
    public void UrlsAreFound(string content)
    {
        Assert.That(_detector.MessageContainsUrl(content), Is.True);
    }

    [TestCase("")]
    [TestCase("just text, no link")]
    public void TextWithoutAUrlIsFine(string content)
    {
        Assert.That(_detector.MessageContainsUrl(content), Is.False);
    }
}

public class AsciiTableBuilderTests
{
    [Test]
    public void ATableWithoutHeadersSaysSo()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new AsciiTableBuilder().Build(), Is.EqualTo("```\nNo data\n```"));
            Assert.That(new AsciiTableBuilder().SetWrapInCodeBlock(false).Build(), Is.EqualTo("No data"));
        });
    }

    [Test]
    public void ColumnsAreAsWideAsTheirWidestCell()
    {
        var table = new AsciiTableBuilder()
            .AddHeader("#", "Player")
            .AddRow(1, "Garma")
            .AddRow(10, "X")
            .SetColumnAlignment(0, AsciiTableBuilder.ColumnAlignment.Right)
            .SetWrapInCodeBlock(false)
            .Build().ReplaceLineEndings("\n");

        Assert.That(table, Is.EqualTo(
            "|  # | Player |\n" +
            "|----|--------|\n" +
            "|  1 | Garma  |\n" +
            "| 10 | X      |"));
    }

    [Test]
    public void ShortRowsAreFilledAndCentredCellsArePadded()
    {
        var table = new AsciiTableBuilder()
            .AddHeader("Name", "Value")
            .AddRow("a")
            .SetColumnAlignment(0, AsciiTableBuilder.ColumnAlignment.Center)
            .SetWrapInCodeBlock(false)
            .Build().ReplaceLineEndings("\n");

        Assert.That(table.Split('\n')[2], Is.EqualTo("|  a   |       |"));
    }
}
