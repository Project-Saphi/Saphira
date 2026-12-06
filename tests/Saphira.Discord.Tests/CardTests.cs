using Discord;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Tests;

public class CardTests
{
    private static List<string> Texts(ContainerBuilder card) =>
        [.. card.Components.OfType<TextDisplayBuilder>().Select(t => t.Content)];

    [Test]
    public void ANewCardHasThePrimaryAccentUnlessGivenAnother()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Card.Create().AccentColor, Is.EqualTo(CardColor.Primary));
            Assert.That(Card.Create(CardColor.Error).AccentColor, Is.EqualTo(CardColor.Error));
        });
    }

    [Test]
    public void AHeaderIsAHeadingWithItsSubtitleBelow()
    {
        var card = Card.Create().WithHeader("Crash Cove", "Track 1");

        Assert.That(Texts(card), Is.EqualTo(new[] { "## Crash Cove\n-# Track 1" }));
    }

    [TestCase(null)]
    [TestCase(" ")]
    public void AHeaderWithoutASubtitleIsJustTheHeading(string? subtitle)
    {
        Assert.That(Texts(Card.Create().WithHeader("Crash Cove", subtitle)), Is.EqualTo(new[] { "## Crash Cove" }));
    }

    [Test]
    public void AHeaderWithAThumbnailSitsBesideTheImage()
    {
        var section = Card.Create().WithHeader("Garma", "Austria", "https://saphi.example/avatar.png").Components.OfType<SectionBuilder>().Single();

        Assert.Multiple(() =>
        {
            Assert.That(((TextDisplayBuilder) section.Components.Single()).Content, Is.EqualTo("## Garma\n-# Austria"));
            Assert.That(((ThumbnailBuilder) section.Accessory).Media.Url, Is.EqualTo("https://saphi.example/avatar.png"));
        });
    }

    [Test]
    public void HeaderLinesLeaveOutEmptyLines()
    {
        var card = Card.Create().WithHeaderLines("Profile", ["first", "", " ", "second"]);

        Assert.That(Texts(card), Is.EqualTo(new[] { "## Profile\nfirst\nsecond" }));
    }

    [Test]
    public void LinesWithinTheBudgetAreOneBlock()
    {
        Assert.That(Texts(Card.Create().WithLines(["a", "b", "c"])), Is.EqualTo(new[] { "a\nb\nc" }));
    }

    [Test]
    public void LinesBeyondTheBudgetAreSummarised()
    {
        // each line takes its length plus a line break: two of them fit in 10 characters
        var card = Card.Create().WithLines(["1234", "5678", "abcd", "efgh"], budget: 10);

        Assert.That(Texts(card), Is.EqualTo(new[] { "1234\n5678\n-# …and 2 more" }));
    }

    [Test]
    public void NoLinesAddNothing()
    {
        Assert.That(Card.Create().WithLines([]).Components, Is.Empty);
    }

    [Test]
    public void TextSubtextAndSeparatorsAreAdded()
    {
        var card = Card.Create()
            .WithText("plain")
            .WithSubtext("small")
            .WithDivider()
            .WithDivider(large: true)
            .WithSpacing();

        var separators = card.Components.OfType<SeparatorBuilder>().ToList();

        Assert.Multiple(() =>
        {
            Assert.That(Texts(card), Is.EqualTo(new[] { "plain", "-# small" }));
            Assert.That(separators.Select(s => (s.Spacing, s.IsDivider)), Is.EqualTo(new[]
            {
                (SeparatorSpacingSize.Small, true),
                (SeparatorSpacingSize.Large, true),
                (SeparatorSpacingSize.Small, false),
            }));
        });
    }

    [Test]
    public void CardsBecomeOneMessage()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Card.Create().WithText("one").ToMessage().Components, Has.Count.EqualTo(1));
            Assert.That(new[] { Card.Create().WithText("one"), Card.Create().WithText("two") }.ToMessage().Components, Has.Count.EqualTo(2));
        });
    }
}

public class AlertEmbedBuilderTests
{
    private static IEnumerable<TestCaseData> Alerts()
    {
        yield return new TestCaseData(new AlertEmbedBuilder("text"), CardColor.Primary, "📝 **Message**").SetName("Primary");
        yield return new TestCaseData(new InfoAlertEmbedBuilder("text"), CardColor.Info, "ℹ️ **Info**").SetName("Info");
        yield return new TestCaseData(new SuccessAlertEmbedBuilder("text"), CardColor.Success, "✅ **Success**").SetName("Success");
        yield return new TestCaseData(new WarningAlertEmbedBuilder("text"), CardColor.Warning, "⚠️ **Warning**").SetName("Warning");
        yield return new TestCaseData(new ErrorAlertEmbedBuilder("text"), CardColor.Error, "⛔ **Error**").SetName("Error");
    }

    [TestCaseSource(nameof(Alerts))]
    public void AnAlertIsOneFieldInItsColour(AlertEmbedBuilder alert, Color color, string title)
    {
        var field = alert.Fields.Single();

        Assert.Multiple(() =>
        {
            Assert.That(alert.Color, Is.EqualTo(color));
            Assert.That(field.Name, Is.EqualTo(title));
            Assert.That(field.Value, Is.EqualTo("text"));
        });
    }
}

public class MessageTextFormatStyleTests
{
    [Test]
    public void TextIsStyledWithMarkdown()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MessageTextFormat.Bold("a"), Is.EqualTo("**a**"));
            Assert.That(MessageTextFormat.Italic("a"), Is.EqualTo("*a*"));
            Assert.That(MessageTextFormat.Underline("a"), Is.EqualTo("__a__"));
            Assert.That(MessageTextFormat.Strikethrough("a"), Is.EqualTo("~~a~~"));
            Assert.That(MessageTextFormat.Code("a"), Is.EqualTo("`a`"));
            Assert.That(MessageTextFormat.Quote("a"), Is.EqualTo("> a"));
            Assert.That(MessageTextFormat.BlockQuote("a"), Is.EqualTo(">>> a"));
            Assert.That(MessageTextFormat.Spoiler("a"), Is.EqualTo("||a||"));
            Assert.That(MessageTextFormat.Heading1("a"), Is.EqualTo("# a"));
            Assert.That(MessageTextFormat.Heading3("a"), Is.EqualTo("### a"));
            Assert.That(MessageTextFormat.MaskedLink("a", "https://b"), Is.EqualTo("[a](https://b)"));
        });
    }
}

public class AsciiTableLayoutTests
{
    [Test]
    public void ATableIsWrappedInACodeBlockByDefault()
    {
        var table = new AsciiTableBuilder().AddHeader("A").AddRow("1").Build().ReplaceLineEndings("\n");

        Assert.That(table, Is.EqualTo("```\n| A |\n|---|\n| 1 |\n```"));
    }

    [Test]
    public void TheSeparatorsCanBeChanged()
    {
        var table = new AsciiTableBuilder()
            .AddHeader("A", "B")
            .AddRow("1", "2")
            .SetColumnSeparator(':')
            .SetHeaderSeparator('=')
            .SetWrapInCodeBlock(false)
            .Build().ReplaceLineEndings("\n");

        Assert.That(table, Is.EqualTo(": A : B :\n:===:===:\n: 1 : 2 :"));
    }

    [Test]
    public void AnAlignmentForAMissingColumnIsIgnored()
    {
        var table = new AsciiTableBuilder()
            .AddHeader("A")
            .AddRow("1")
            .SetColumnAlignment(5, AsciiTableBuilder.ColumnAlignment.Right)
            .SetWrapInCodeBlock(false)
            .Build().ReplaceLineEndings("\n");

        Assert.That(table, Is.EqualTo("| A |\n|---|\n| 1 |"));
    }
}
