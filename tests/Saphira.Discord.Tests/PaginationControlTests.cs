using Discord;
using Discord.Interactions;
using Moq;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Discord.Pagination;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;

namespace Saphira.Discord.Tests;

/// <summary>A user presses a card's buttons or picks from its dropdowns.</summary>
public class PaginationControlTests
{
    private const ulong Owner = 1;
    private const string Expired = "These controls have expired. Run the command again to browse.";

    private static readonly IReadOnlyList<int> Items = Enumerable.Range(1, 25).ToList();

    private Mock<IMessageLogger> _logger = null!;
    private PaginationComponentHandler _handler = null!;
    private List<PageView<int>> _rendered = null!;

    [SetUp]
    public void SetUp()
    {
        _logger = new Mock<IMessageLogger>();
        _handler = new PaginationComponentHandler(_logger.Object, TimeProvider.System, new Configuration());
        _rendered = [];
    }

    private PaginatedCardBuilder<int> Builder() =>
        new PaginatedCardBuilder<int>(_handler)
            .WithPageSize(10)
            .WithRenderer(view =>
            {
                _rendered.Add(view);
                return new ContainerBuilder().WithTextDisplay(string.Join(",", view.Items));
            });

    /// <summary>A button press or dropdown pick by <paramref name="userId"/>; the message edit it causes lands in <paramref name="edits"/>.</summary>
    private static Mock<IComponentInteraction> Press(ulong userId = Owner, List<MessageProperties>? edits = null)
    {
        var user = new Mock<IUser>();
        user.SetupGet(u => u.Id).Returns(userId);

        var component = new Mock<IComponentInteraction>();
        component.SetupGet(c => c.User).Returns(user.Object);
        component
            .Setup(c => c.ModifyOriginalResponseAsync(It.IsAny<Action<MessageProperties>>(), It.IsAny<RequestOptions>()))
            .Callback((Action<MessageProperties> edit, RequestOptions _) =>
            {
                var properties = new MessageProperties();
                edit(properties);
                edits?.Add(properties);
            })
            .ReturnsAsync((IUserMessage) null!);

        return component;
    }

    /// <summary>The ephemeral messages sent through <paramref name="method"/>, e.g. RespondAsync.</summary>
    private static List<string> Sent(Mock<IComponentInteraction> component, string method) =>
        [.. component.Invocations
            .Where(i => i.Method.Name == method)
            .Select(i =>
            {
                var parameters = i.Method.GetParameters();
                Assert.That(i.Arguments[Array.FindIndex(parameters, p => p.Name == "ephemeral")], Is.True, "only the user who pressed sees it");
                return (string) i.Arguments[Array.FindIndex(parameters, p => p.Name == "text")]!;
            })];

    private static bool Deferred(Mock<IComponentInteraction> component) =>
        component.Invocations.Any(i => i.Method.Name == "DeferAsync");

    [Test]
    public async Task NextAndPreviousTurnThePageAndEditTheMessage()
    {
        var card = await Builder().WithItems(Items).BuildAsync();
        var edits = new List<MessageProperties>();

        await _handler.HandleNextPage(card.Id, Press(edits: edits).Object);
        await _handler.HandleNextPage(card.Id, Press(edits: edits).Object);
        await _handler.HandlePreviousPage(card.Id, Press(edits: edits).Object);

        Assert.Multiple(() =>
        {
            Assert.That(_rendered.Select(v => v.Page), Is.EqualTo(new[] { 1, 2, 3, 2 }));
            Assert.That(edits, Has.Count.EqualTo(3));
            Assert.That(edits[0].Flags.Value, Is.EqualTo(MessageFlags.ComponentsV2));
            Assert.That(edits[0].Components.Value, Is.Not.Null);
        });
    }

    [Test]
    public async Task ThePressIsAcknowledgedBeforeThePageLoads()
    {
        var card = await Builder().WithItems(Items).BuildAsync();
        var press = Press();

        await _handler.HandleNextPage(card.Id, press.Object);

        var calls = press.Invocations.Select(i => i.Method.Name).Where(n => n.EndsWith("Async")).ToList();
        Assert.That(calls, Is.EqualTo(new[] { "DeferAsync", "ModifyOriginalResponseAsync" }));
    }

    [Test]
    public async Task AnEmbedCardKeepsItsEmbed()
    {
        var card = await new PaginatedCardBuilder<int>(_handler)
            .WithItems(Items)
            .WithEmbedRenderer(view => new EmbedBuilder().WithDescription($"page {view.Page}"))
            .BuildAsync();
        var edits = new List<MessageProperties>();

        await _handler.HandleNextPage(card.Id, Press(edits: edits).Object);

        Assert.Multiple(() =>
        {
            Assert.That(edits.Single().Embed.Value.Description, Is.EqualTo("page 2"));
            Assert.That(edits.Single().Flags.IsSpecified, Is.False);
        });
    }

    [Test]
    public async Task SwitchingStartsOverOnTheFirstPage()
    {
        var card = await Builder()
            .WithItems(view => view == "odd" ? Items.Where(i => i % 2 == 1).ToList() : Items)
            .WithViews("Pick", [new CardViewOption("all", "All"), new CardViewOption("odd", "Odd")])
            .BuildAsync();

        await _handler.HandleNextPage(card.Id, Press().Object);
        await _handler.HandleSwitch(card.Id, Press().Object, CardSwitcher.ViewKey, "odd");
        await _handler.HandleNextPage(card.Id, Press().Object);

        Assert.That(_rendered.Select(v => (v.Page, v.View)), Is.EqualTo(new[] { (1, "all"), (2, "all"), (1, "odd"), (2, "odd") }));
    }

    [Test]
    public async Task APageThatNoLongerExistsShowsTheLastOne()
    {
        var total = 30;
        var requests = new List<int>();
        var card = await Builder()
            .WithFetch(request =>
            {
                requests.Add(request.Page);
                return Task.FromResult(new PageResult<int>([request.Page], total));
            })
            .BuildAsync();

        await _handler.HandleNextPage(card.Id, Press().Object);
        total = 5; // meanwhile the list shrank to one page
        await _handler.HandleNextPage(card.Id, Press().Object);

        Assert.Multiple(() =>
        {
            Assert.That(requests, Is.EqualTo(new[] { 1, 2, 3, 1 }));
            Assert.That(_rendered[^1].Page, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ExpiredControlsSaySo()
    {
        var press = Press();

        await _handler.HandleNextPage(Guid.NewGuid(), press.Object);

        Assert.Multiple(() =>
        {
            Assert.That(Sent(press, "RespondAsync"), Is.EqualTo(new[] { Expired }));
            Assert.That(Deferred(press), Is.False);
        });
    }

    [Test]
    public async Task OnlyTheOwnerMayUseTheControls()
    {
        var card = await Builder().WithItems(Items).WithOwner(Owner).BuildAsync();
        var stranger = Press(userId: 2);

        await _handler.HandleNextPage(card.Id, stranger.Object);
        await _handler.HandleNextPage(card.Id, Press(userId: Owner).Object);

        Assert.Multiple(() =>
        {
            Assert.That(Sent(stranger, "RespondAsync").Single(), Does.StartWith("Only the person who ran this command"));
            Assert.That(Deferred(stranger), Is.False);
            Assert.That(_rendered.Select(v => v.Page), Is.EqualTo(new[] { 1, 2 }));
        });
    }

    [Test]
    public async Task AFilterWithoutAMessageGivesAGeneralOne()
    {
        var card = await Builder().WithItems(Items).WithFilter(_ => Task.FromResult(new PaginationFilterResult(false))).BuildAsync();
        var press = Press();

        await _handler.HandleNextPage(card.Id, press.Object);

        Assert.That(Sent(press, "RespondAsync"), Is.EqualTo(new[] { "You cannot use these controls." }));
    }

    [Test]
    public async Task APageThatFailsToLoadIsLoggedAndTheUserToldAndTheCardStaysOnItsPage()
    {
        var card = await Builder()
            .WithFetch(request => request.Page == 2
                ? throw new HttpRequestException("api down")
                : Task.FromResult(new PageResult<int>([request.Page], 30)))
            .BuildAsync();
        var failing = Press();

        await _handler.HandleNextPage(card.Id, failing.Object);
        await _handler.HandlePreviousPage(card.Id, Press().Object);

        Assert.Multiple(() =>
        {
            Assert.That(Sent(failing, "FollowupAsync"), Is.EqualTo(new[] { "That page could not be loaded. Please try again in a moment." }));
            Assert.That(_rendered.Select(v => v.Page), Is.EqualTo(new[] { 1, 1 }), "previous from page 1 stays on page 1");
        });
        _logger.Verify(l => l.Log(LogSeverity.Error, "Saphira", It.Is<string>(m => m.Contains("page 2")), It.IsAny<HttpRequestException>()));
    }

    [Test]
    public async Task ACardCannotBeRegisteredTwice()
    {
        var card = await Builder().WithItems(Items).BuildAsync();
        var state = new PaginationState(new Pagination.Pagination(card.Id, 1, 10, 25), new Dictionary<string, string?>(), (_, _, s) => throw new NotImplementedException());

        Assert.Throws<ArgumentException>(() => _handler.RegisterPagination(card.Id, state));
    }
}

/// <summary>The component ids Discord sends back are parsed before the handler sees them.</summary>
public class PaginationInteractionTests
{
    private PaginationComponentHandler _handler = null!;
    private Mock<IComponentInteraction> _component = null!;
    private PaginationInteraction _module = null!;

    [SetUp]
    public void SetUp()
    {
        _handler = new PaginationComponentHandler(new Mock<IMessageLogger>().Object, TimeProvider.System, new Configuration());
        _component = new Mock<IComponentInteraction>();

        var context = new Mock<IInteractionContext>();
        context.SetupGet(c => c.Interaction).Returns(_component.Object);

        _module = new PaginationInteraction(_handler);
        ((IInteractionModuleBase) _module).SetContext(context.Object);
    }

    private List<string> Responses() =>
        [.. _component.Invocations
            .Where(i => i.Method.Name == "RespondAsync")
            .Select(i => (string) i.Arguments[0]!)];

    [Test]
    public async Task AnInvalidIdIsRefused()
    {
        await _module.HandlePreviousPage("not-a-guid");
        await _module.HandleNextPage("not-a-guid");
        await _module.HandleSelect("not-a-guid", "view", ["a"]);
        await _module.HandleSelect(Guid.NewGuid().ToString(), "view", []);

        Assert.That(Responses(), Is.EqualTo(Enumerable.Repeat("Invalid pagination ID.", 4)));
    }

    [Test]
    public async Task AValidIdIsHandedToTheHandler()
    {
        var id = Guid.NewGuid().ToString();

        await _module.HandlePreviousPage(id);
        await _module.HandleNextPage(id);
        await _module.HandleSelect(id, "view", ["a"]);

        // the card is unknown to the handler, so it answers that the controls expired
        Assert.That(Responses(), Has.All.StartWith("These controls have expired"));
    }
}
