using Discord;
using Moq;
using Saphira.Discord.Interaction.Wiki;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Wiki;

namespace Saphira.Discord.Interaction.Tests;

public class WikiAnswerBuilderTests
{
    private const string Question = "does 60 fps add *lag*?";

    private static Embed Build(params WikiSearchResult[] results)
    {
        var client = new Mock<ISaphiApiClient>();
        client.Setup(c => c.ToAbsoluteUrl(It.IsAny<string?>())).Returns((string? path) => $"https://saphi.example{path}");
        return new WikiAnswerBuilder(client.Object).Build(Question, results);
    }

    private const string ReadMore = "[**Read more in the wiki →**]";

    private static WikiSearchResult Section(string page, string? section, string url, double score) =>
        new() { PageTitle = page, SectionTitle = section, Url = url, Excerpt = "No *lag*.", Score = score };

    [Test]
    public void TheBestSectionIsQuotedAndLinkedBelowTheQuestion()
    {
        var answer = Build(Section("60 FPS", "How it works", "/wiki/fps#how", 1));

        Assert.Multiple(() =>
        {
            Assert.That(answer.Author?.Name, Is.EqualTo($"💬 {Question}"));
            Assert.That(answer.Title, Is.EqualTo("📖 How it works"));
            Assert.That(answer.Url, Is.EqualTo("https://saphi.example/wiki/fps#how"));
            Assert.That(answer.Description, Is.EqualTo($"-# 60 FPS\n\nNo \\*lag\\*.\n\n{ReadMore}(https://saphi.example/wiki/fps#how)"));
            Assert.That(answer.Fields, Is.Empty);
        });
    }

    [Test]
    public void TheIntroOfAPageIsTitledAfterThePage()
    {
        var answer = Build(Section("Mirror Mode", null, "/m", 1));

        Assert.Multiple(() =>
        {
            Assert.That(answer.Title, Is.EqualTo("📖 Mirror Mode"));
            Assert.That(answer.Description, Does.StartWith("No "));
        });
    }

    [TestCase("Bot items", "-# Bots › Bot items")]
    [TestCase("Bots", "-# Bots")]
    public void ASubsectionNamesItsParentOnce(string parent, string path)
    {
        var section = Section("Bots", "Blocking", "/b", 1);
        section.ParentSectionTitle = parent;

        Assert.That(Build(section).Description.Split('\n')[0], Is.EqualTo(path));
    }

    [Test]
    public void ParagraphsAreSetApartAndTableRowsBecomeAList()
    {
        var section = Section("Engines", null, "/e", 1);
        section.Excerpt = "The engines:\nEngine | Speed | Turning\nBalanced | 12 | 9\nOnly turning differs.\nThat's all.";

        Assert.That(Build(section).Description, Is.EqualTo(
            "The engines:\n\n- **Engine**: Speed · Turning\n- **Balanced**: 12 · 9\n\nOnly turning differs.\n\nThat's all.\n\n" +
            $"{ReadMore}(https://saphi.example/e)"));
    }

    [Test]
    public void OnlySectionsThatMatchAboutAsWellAreLinkedToo()
    {
        var answer = Build(
            Section("Controls", "Remapping", "/a", 1),
            Section("Cheats", null, "/b", 0.9),
            Section("Bots", null, "/c", 0.5));

        Assert.That(answer.Fields.Single().Value, Is.EqualTo("- [Cheats](https://saphi.example/b)"));
    }

    [Test]
    public void WithoutResultsItPointsToTheWiki()
    {
        var answer = Build();

        Assert.Multiple(() =>
        {
            Assert.That(answer.Author?.Name, Is.EqualTo($"💬 {Question}"));
            Assert.That(answer.Fields.Single().Value, Does.Contain("couldn't find anything").And.Contain("https://saphi.example/wiki"));
        });
    }
}
