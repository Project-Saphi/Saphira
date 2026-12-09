using Discord;
using Moq;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Discord.Pagination;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;

namespace Saphira.Discord.Tests;

using PaginationModel = Saphira.Discord.Pagination.Pagination;

public class PaginationModelTests
{
    [Test]
    public void ThePageCountRoundsUpAndIsAtLeastOne()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new PaginationModel(Guid.Empty, 1, 10, 21).GetPageCount(), Is.EqualTo(3));
            Assert.That(new PaginationModel(Guid.Empty, 1, 10, 0).GetPageCount(), Is.EqualTo(1));
        });
    }

    [Test]
    public void PreviousAndNextStopAtTheEnds()
    {
        var first = new PaginationModel(Guid.Empty, 1, 10, 30);
        var last = new PaginationModel(Guid.Empty, 3, 10, 30);

        Assert.Multiple(() =>
        {
            Assert.That(first.GetPreviousPage(), Is.EqualTo(1));
            Assert.That(first.GetNextPage(), Is.EqualTo(2));
            Assert.That(first.IsFirstPage(), Is.True);
            Assert.That(last.GetNextPage(), Is.EqualTo(3));
            Assert.That(last.IsLastPage(), Is.True);
            Assert.That(last.GetOffset(), Is.EqualTo(20));
        });
    }

    [TestCase(0, 10, 10)]
    [TestCase(3, 10, 20)]
    public void AnImpossiblePageIsRejected(int page, int pageSize, int items)
    {
        Assert.Throws<ArgumentException>(() => new PaginationModel(Guid.Empty, page, pageSize, items));
    }
}

public class PaginatedCardBuilderTests
{
    private static readonly IReadOnlyList<int> Items = Enumerable.Range(1, 25).ToList();

    private PaginationComponentHandler _handler = null!;
    private List<PageView<int>> _rendered = null!;

    [SetUp]
    public void SetUp()
    {
        _handler = new PaginationComponentHandler(new Mock<IMessageLogger>().Object, TimeProvider.System, new Configuration());
        _rendered = [];
    }

    private PaginatedCardBuilder<int> Builder() =>
        new PaginatedCardBuilder<int>(_handler)
            .WithPageSize(10)
            .WithEmbedRenderer(view =>
            {
                _rendered.Add(view);
                return new EmbedBuilder().WithDescription(string.Join(",", view.Items));
            });

    private static List<IMessageComponent> Controls(PaginatedCard card) =>
        card.Components.Components.OfType<ActionRowComponent>().SelectMany(r => r.Components).ToList();

    private static ButtonComponent PageLabel(PaginatedCard card) =>
        Controls(card).OfType<ButtonComponent>().Single(b => b.CustomId.StartsWith(PaginationComponentHandler.PagePrefix));

    [Test]
    public async Task TheFirstPageIsShownWithPageButtons()
    {
        var card = await Builder().WithItems(Items).BuildAsync();

        Assert.Multiple(() =>
        {
            Assert.That(card.Embed!.Description, Is.EqualTo("1,2,3,4,5,6,7,8,9,10"));
            Assert.That(card.TotalItems, Is.EqualTo(25));
            Assert.That(PageLabel(card).Label, Is.EqualTo("1 / 3"));
            Assert.That(Controls(card).OfType<ButtonComponent>().First().IsDisabled, Is.True, "previous is disabled on the first page");
        });
    }

    [Test]
    public async Task StartOnLastPageOpensOnTheLastPage()
    {
        var card = await Builder().WithItems(Items).StartOnLastPage().BuildAsync();

        Assert.Multiple(() =>
        {
            Assert.That(card.Embed!.Description, Is.EqualTo("21,22,23,24,25"));
            Assert.That(PageLabel(card).Label, Is.EqualTo("3 / 3"));
            Assert.That(_rendered.Single().Offset, Is.EqualTo(20));
        });
    }

    [Test]
    public async Task ASinglePageHasNoPageButtons()
    {
        var card = await Builder().WithItems([1, 2]).BuildAsync();

        Assert.That(Controls(card), Is.Empty);
    }

    [Test]
    public async Task NoItemsStillGiveOnePage()
    {
        var card = await Builder().WithItems([]).BuildAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_rendered.Single().PageCount, Is.EqualTo(1));
            Assert.That(card.TotalItems, Is.Zero);
        });
    }

    [Test]
    public async Task ViewsBecomeADropdownWithTheChosenOptionPreselected()
    {
        var card = await Builder()
            .WithItems(view => view == "odd" ? Items.Where(i => i % 2 == 1).ToList() : Items)
            .WithViews("Pick", [new CardViewOption("all", "All"), new CardViewOption("odd", "Odd")], "odd")
            .BuildAsync();

        var menu = Controls(card).OfType<SelectMenuComponent>().Single();

        Assert.Multiple(() =>
        {
            Assert.That(menu.Placeholder, Is.EqualTo("Pick"));
            Assert.That(menu.Options.Single(o => o.IsDefault == true).Value, Is.EqualTo("odd"));
            Assert.That(card.TotalItems, Is.EqualTo(13));
            Assert.That(_rendered.Single().View, Is.EqualTo("odd"));
        });
    }

    [Test]
    public async Task AnUnknownInitialOptionFallsBackToTheFirst()
    {
        await Builder()
            .WithItems(Items)
            .WithViews("Pick", [new CardViewOption("a", "A"), new CardViewOption("b", "B")], "missing")
            .BuildAsync();

        Assert.That(_rendered.Single().View, Is.EqualTo("a"));
    }

    [Test]
    public async Task ASwitcherSeesTheSelectionsBeforeIt()
    {
        IReadOnlyDictionary<string, string?>? seen = null;

        await Builder()
            .WithItems(Items)
            .WithViews("Mode", [new CardViewOption("tt", "TT"), new CardViewOption("rr", "RR")], "rr")
            .WithSwitcher("category", "Category", selections =>
            {
                seen = new Dictionary<string, string?>(selections);
                return [new CardViewOption("1", "One"), new CardViewOption("2", "Two")];
            })
            .BuildAsync();

        Assert.Multiple(() =>
        {
            Assert.That(seen![CardSwitcher.ViewKey], Is.EqualTo("rr"));
            Assert.That(_rendered.Single().Get("category"), Is.EqualTo("1"));
        });
    }

    [Test]
    public async Task ASwitcherWithOneOptionIsNotShown()
    {
        var card = await Builder()
            .WithItems([1])
            .WithViews("Pick", [new CardViewOption("only", "Only")])
            .BuildAsync();

        Assert.Multiple(() =>
        {
            Assert.That(Controls(card), Is.Empty);
            Assert.That(_rendered.Single().View, Is.EqualTo("only"));
        });
    }

    [Test]
    public async Task ACardRendererPutsTheControlsIntoTheCard()
    {
        var card = await new PaginatedCardBuilder<int>(_handler)
            .WithItems(Items)
            .WithRenderer(view => new ContainerBuilder().WithTextDisplay(string.Join(",", view.Items)))
            .BuildAsync();

        Assert.Multiple(() =>
        {
            Assert.That(card.Embed, Is.Null);
            Assert.That(card.Components.Components.Single(), Is.InstanceOf<ContainerComponent>());
        });
    }

    [Test]
    public async Task BuildingWithoutItemsOrARendererFails()
    {
        await Assert.MultipleAsync(async () =>
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => new PaginatedCardBuilder<int>(_handler).WithItems(Items).BuildAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(() => Builder().BuildAsync());
        });
    }

    [Test]
    public async Task AFetchIsAskedForTheRightPage()
    {
        var requests = new List<PageRequest>();

        await Builder()
            .WithFetch(request =>
            {
                requests.Add(request);
                return Task.FromResult(new PageResult<int>([1, 2, 3], 45));
            })
            .StartOnLastPage()
            .BuildAsync();

        Assert.That(requests.Select(r => r.Page), Is.EqualTo(new[] { 1, 5 }));
    }
}
