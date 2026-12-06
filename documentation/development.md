[<- Back](../README.md)

# Developer Documentation

## Table of Contents

- [Project Structure](#project-structure)
- [Event Subscribers](#event-subscribers)
- [Cronjobs](#cronjobs)
- [Preconditions](#command-preconditions)
- [Autocompletion and ValueProviders](#autocompletion-and-valueproviders)
- [Logging](#logging)
- [Pagination](#pagination)
- [ASCII Tables](#ascii-tables)
- [Message Content Policies](#message-content-policies)
- [Settings](#settings)
- [Tests](#tests)

## Project Structure

Saphira is organized into multiple assemblies, each responsible for a specific domain:

| Assembly | Description |
|----------|-------------|
| Saphira | Main entry point and application startup |
| Saphira.Core | Core application logic such as configuration, cronjobs, event system, logging, and security |
| Saphira.Discord | Discord client integration, event subscribers, messaging utilities, and pagination |
| Saphira.Discord.Core | Discord abstractions including preconditions, value providers, type converters, interaction handling, and entity models |
| Saphira.Discord.Interaction | Slash commands, user commands, and component handlers |
| Saphira.Saphi.Core | Domain entities for Saphi data models |
| Saphira.Saphi.Api | Integration with the Saphi REST API |
| Saphira.Saphi.Interaction | Saphi-specific value providers for autocompletion |

When creating new code, make sure you place it in the appropriate assembly based on its purpose.

## Event Subscribers

Since [Discord.NET](https://docs.discordnet.dev/index.html)'s way of subscribing to events is very barebones, I decided to wrap a thin layer around the event system. Basically, it allows you to move event subscribers to a separate class and auto-register them, so you don't need to take care of instantiating the class and manually registering the event subscriber.

First, create your event subscriber:

```csharp
using Discord;
using Discord.WebSocket;
using Saphira.Core.Event;
using Saphira.Core.Logging;

namespace Saphira.Discord.Event;

public class CustomReadyEventSubscriber(DiscordSocketClient client, IMessageLogger logger) : IEventSubscriber
{
    private bool _isRegistered = false;

    public void Register()
    {
        if (_isRegistered) return;

        client.Ready += HandleReadyAsync;
        _isRegistered = true;
    }

    public void Unregister()
    {
        if (!_isRegistered) return;

        client.Ready -= HandleReadyAsync;
        _isRegistered = false;
    }

    private Task HandleReadyAsync()
    {
        logger.Log(LogSeverity.Info, "Saphira", "Bot is ready");
        return Task.CompletedTask;
    }
}
```

Event subscribers need to implement the `IEventSubscriber` interface. This interface requires 2 methods `Register()` and `Unregister()`, although `Unregister()` is currently not used. From there, you can just subscribe to any event from the client that you want and extend with a custom method - in this example the `HandleReadyAsync()` method.

After creating your event subscriber, you can attach the custom `AutoRegister` attribute to it:

```csharp
using Discord;
using Discord.WebSocket;
using Saphira.Core.Event;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;

namespace Saphira.Discord.Event;

[AutoRegister]
public class CustomReadyEventSubscriber(DiscordSocketClient client, IMessageLogger logger) : IEventSubscriber
{
    // Other code ...
}
```

And that's it! The event subscriber will now automatically be loaded into the service collection.

## Cronjobs

I am going to preface this section by saying: What I implemented aren't cronjobs, even though I call them that. They are tasks which are scheduled at a certain interval. I call them cronjobs because I feel the word "cronjob" is associated more with any kind of time-based execution these days.

Creating a new cronjob is super easy:

```csharp
using Saphira.Core.Cronjob;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;

namespace Saphira.Core.Security.Cooldown;

[AutoRegister]
public class TestCronjob(IMessageLogger logger) : ICronjob
{
    public Task ExecuteAsync()
    {
        logger.Log(LogSeverity.Info, "Saphira", "Running test cronjob!");
        return Task.CompletedTask;
    }

    public TimeSpan GetStartDelay()
    {
        return GetInterval();
    }

    public TimeSpan GetInterval()
    {
        return TimeSpan.FromMinutes(30);
    }
}
```

Cronjobs need to implement the `ICronjob` interface, which requires 3 methods to be implemented:

- `ExecuteAsync()` contains the execution logic of the cronjob
- `GetStartDelay()` must return a `TimeSpan` which defines how long the first execution is delayed after the bot is started
- `GetInterval()` must return a `TimeSpan` which defines how long the next execution is delayed

When creating a cronjob, you can attach the `AutoRegister` attribute to it, so that the cronjob is automatically registered in the `CronjobScheduler`.

## Preconditions

There are 4 command preconditions that I find useful when developing new commands:

- `RequireTeamMemberRole`
- `RequireTextChannel`
- `RequireCommandAllowedChannel`
- `RequireCooldownExpired`

Instead of binding commands to permissions, I often bind commands to roles. Saphira, for example, has a bunch of moderation commands that are generally available for all team members. That's what the `RequireTeamMemberRole` precondition does - it checks for the `Saphi Team` role and restricts commands to users with that role.

Most commands I develop are text-based and don't make any sense for non-text channels, such as voice channels or event channels. That's why I added the `RequireTextChannel` precondition, as this allows you to restrict a command to text channels. And since you usually want to restrict commands to certain text channels, there is also the `RequireCommandAllowedChannel` precondition.

The `RequireCooldownExpired` precondition allows you to add a cooldown to commands. The cooldown comes from the configuration: `commands.per_command.<command name>.cooldown`, or `commands.default_cooldown` if the command has none of its own. If the attribute is not present, the command has no cooldown. Users with the `Saphi Team` role are exempt from cooldowns.

## Autocompletion and ValueProviders

[Discord.NET](https://docs.discordnet.dev/index.html) allows building custom autocompletion handlers, but by default the existing design pattern causes you to write very repetitive and similar code, especially if you have object lists that have a very similar structure. That's why I have added the concept of a `ValueProvider` on top, which allows the fast creation of basic autocompletion handlers.

Using a `ValueProvider` is really simple. First, you need an entity:

```csharp
using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.User;

public class Player
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("username")]
    public string Username { get; set; }

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; }

    [JsonPropertyName("country_id")]
    public int CountryId { get; set; }

    [JsonPropertyName("country_name")]
    public string CountryName { get; set; }

    [JsonPropertyName("status")]
    public int Status { get; set; }

    [JsonPropertyName("discord")]
    public string? Discord { get; set; }
}
```

The entity can come from anywhere - in this example it's a REST entity from an external API, so it also contains JSON decoding instructions. Next, you can implement the actual `ValueProvider`.

```csharp
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

public class PlayerValueProvider(ISaphiApiClient client) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var result = await client.GetPlayersAsync();

        if (!result.Success || result.Response == null)
        {
            return [];
        }

        return [.. result.Response.Data.Select(p => new Value(p.Id, p.DisplayName))];
    }
}
```

The `GenericAutocompleteHandler` already does all the logic for you, so creating a new `ValueProvider` is all you need to do. Now you can specify the `PlayerValueProvider` when creating a new command:

```csharp
using Discord.Interactions;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

public class PBsCommand : BaseCommand
{
    [SlashCommand("pbs", "Get personal best times of a player")]
    public async Task HandleCommand([Autocomplete(typeof(GenericAutocompleteHandler<PlayerValueProvider>))] int player)
    {
        // Other code ...
    }
}
```

To be able to use a `ValueProvider` as a dependency, you can attach the `AutoRegister` attribute to it. That way, the `ValueProvider` is automatically added to the service collection when Saphira is started:

```csharp
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

[AutoRegister]
public class PlayerValueProvider(ISaphiApiClient client) : IValueProvider
{
    // Other code ...
}
```

## Logging

There is a `ConsoleMessageLogger` utility, which allows logging messages at different severities and in different colors to the console. Using the `ConsoleMessageLogger` is really simple:

```csharp
using Discord;
using Discord.WebSocket;
using Saphira.Core.Event;
using Saphira.Core.Logging;

namespace Saphira.Discord.Event;

public class ReadyEventSubscriber(DiscordSocketClient client, IMessageLogger logger) : IEventSubscriber
{
    private bool _isRegistered = false;

    public void Register()
    {
        if (_isRegistered) return;

        client.Ready += HandleReadyAsync;
        _isRegistered = true;
    }

    public void Unregister()
    {
        if (!_isRegistered) return;

        client.Ready -= HandleReadyAsync;
        _isRegistered = false;
    }

    private Task HandleReadyAsync()
    {
        logger.Log(LogSeverity.Info, "Saphira", "Connection to Discord established");
        logger.Log(LogSeverity.Info, "Saphira", "Saphira started successfully");

        return Task.CompletedTask;
    }
}
```

The `IMessageLogger` here is an instance of the `ConsoleMessageLogger`. It has only a single method `Log`, with 4 different parameters:

- `severity` - An instance of `Discord.LogSeverity` which specifies the severity level
- `source`  - A string which contains the source of the log entry - can be any arbitrary string
- `message` - The message that should be logged - can be any arbitrary string
- `exception` - An instance of `System.Exception` which contains an exception (optional)

Depending on the severity, different colors are used:

| Severity | Color     |
|----------|-----------|
| Critical | Dark Red  |
| Error    | Red       |
| Warning  | Yellow    |
| Info     | White     |
| Verbose  | Gray      |
| Debug    | Dark Gray |

Messages written to the console using the `ConsoleMessageLogger` will look like this:

```
[12:03:12] [Gateway] Connecting
[12:03:13] [Gateway] Connected
[12:03:13] [Saphira] Registering commands to guild 1080098783184040006 ...
[12:03:13] [Saphira] Connection to Discord established.
[12:03:13] [Saphira] Saphira started successfully.
[12:03:13] [Gateway] Ready
```

All messages contain the current timestamp, the source, and the message.

## Pagination

When a command returns a large dataset (such as a leaderboard, lists of tracks, or player statistics), pagination keeps each message short and below Discord's limits. Saphira provides one builder for this, `PaginatedCardBuilder<T>`, which draws a page, appends the controls below it and handles every click on them.

### Pagination Architecture

| Class | Description |
|-------|-------------|
| `PaginatedCardBuilder<T>` | Builds the first page and registers the pagination; draws every further page on demand |
| `PaginationComponentHandler` | Singleton that keeps the state of every open pagination and routes clicks to it. States expire after `pagination.timeout` (10 minutes by default) |
| `PaginatedCard` | The built first page: `Components` (and `Embed` for embed pages), `TotalItems` and the pagination `Id` |
| `PageRequest` / `PageResult<T>` | What a fetch callback is asked for (page, page size, switcher selections) and what it returns (items, total) |
| `PageView<T>` | What a renderer gets: the items of the page, page number, page count, total and selections |
| `CardViewOption` | One option of a switcher: value, label, optional description and emote |

Inject the `PaginationComponentHandler` into your command constructor:

```csharp
public class TracksCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler) : SaphiCommand(client, catalog)
{
    // Other code ...
}
```

### Items

Items come either from memory or are fetched page by page:

- `WithItems(items)` - The complete list, paged in memory
- `WithItems(view => items)` - In-memory items that depend on the main switcher, e.g. filtered by category
- `WithFetch(async request => new PageResult<T>(items, total))` - Fetches one page at a time, e.g. from the API. `request.Page`, `request.PageSize` and `request.Get(switcherKey)` describe the page that is asked for

### Rendering

Each page is drawn either as a Components V2 card or as a classic embed:

- `WithRenderer(page => ContainerBuilder)` - A card, sent with `FollowupCardAsync(card.Components)`. Good for long text such as leaderboards
- `WithEmbedRenderer(page => EmbedBuilder)` - An embed, sent with `FollowupEmbedAsync(card.Embed!, card.Components)`. Good for small cards side by side as inline fields (3 per row, or 2 next to a thumbnail; at most 25 fields)

The helpers in `Saphira.Discord.Messaging` cover the common layouts: `Card` for cards, and `EmbedLayout` for embeds (`WithEmptyLine`, `WithEmptyColumn`, `WithTwoColumns` and `Column`, which keeps a field value under Discord's limit of 1024 characters).

### Switchers

Switchers change what a page shows without running the command again, such as the game mode, collection or category. Every switcher is a dropdown below the page; one with fewer than two options is hidden.

- `WithViews(placeholder, options, initialView)` - The main switcher, read back as `request.View` and `page.View`
- `WithSwitcher(key, placeholder, selections => options, initialValue)` - A further switcher. Its options may depend on the switchers before it, e.g. the categories of the selected game mode. When a change elsewhere makes the selected option disappear, the first remaining one is selected

Switching starts over at the start page. By default that is the first page; `StartOnLastPage()` opens on the last page instead and returns there after a switch, e.g. for a history whose newest entries come last.

### Access

- `WithOwner(userId)` - Only the user who ran the command may use the controls; others are told so privately
- `WithFilter(component => ...)` - A custom check of who may use the controls

Without either, anyone may use them, which suits public answers such as `/achievements` and `/metrics`.

### Example

```csharp
var card = await new PaginatedCardBuilder<Track>(paginationComponentHandler)
    .WithPageSize(12)
    .WithItems(tracks)
    .WithEmbedRenderer(page =>
    {
        var embed = new EmbedBuilder()
            .WithColor(CardColor.Primary)
            .WithTitle("Saphi Tracks")
            .WithDescription($"{page.TotalItems} tracks");

        foreach (var track in page.Items)
        {
            embed.AddField(track.Name, $"by {track.Author}", inline: true);
        }

        return embed;
    })
    .WithOwner(Context.User.Id)
    .BuildAsync();

await FollowupEmbedAsync(card.Embed!, card.Components);
```

If a command builds a card but then doesn't send it (e.g. because the API failed), call `paginationComponentHandler.UnregisterPagination(card.Id)` so its state doesn't linger until it expires.

## ASCII Tables

It's 2025 and yet Discord still provides no way to display content as a table. While embeds support up to 3 columns they don't have a very nice mobile layout and are also limited by the maximum amount of characters in embed fields.

That's where ASCII tables come into play: Free from some of the restrictions of embeds, ASCII tables can be a nice alternative to displaying tables. The `AsciiTableBuilder` is a utility class to build such tables and render them. It automatically handles column width calculations, text alignment, and wrapping content in code blocks for proper monospace formatting.

```csharp
using Saphira.Discord.Messaging;

var table = new AsciiTableBuilder()
    .AddHeader("Track", "Player", "Time")
    .AddRow("Crash Cove", "Garma", "1:15.23")
    .AddRow("Roo's Tubes", "Niikasd", "1:42.89")
    .AddRow("Tiger Temple", "RedHot", "1:38.45")
    .Build();

await ReplyAsync(table);
```

This produces:

```
| Track        | Player  | Time    |
|--------------|---------|---------|
| Crash Cove   | Garma   | 1:15.23 |
| Roo's Tubes  | Niikasd | 1:42.89 |
| Tiger Temple | RedHot  | 1:38.45 |
```

ASCII tables come with various customization options:

```csharp
var table = new AsciiTableBuilder()
    .AddRow(123, 456.78, true)                                          // Works with any object type
    .SetColumnAlignment(0, AsciiTableBuilder.ColumnAlignment.Left)      // Left aligned text in the first column
    .SetColumnAlignment(1, AsciiTableBuilder.ColumnAlignment.Right)     // Right aligned text in the second column
    .SetColumnAlignment(2, AsciiTableBuilder.ColumnAlignment.Center)    // Centered text in the third column
    .SetColumnSeparator('│')                                            // Unicode box drawing character
    .SetHeaderSeparator('═')                                            // Unicode box drawing character
    .SetWrapInCodeBlock(false)                                          // Don't wrap in code block (rarely needed)
    .Build();
```

## Message Content Policies

What members may post in server channels is decided by `MessageContentPolicy` subclasses in `Saphira.Discord.Moderation.Policy`. A policy judges one concern and returns a `PolicyVerdict`:

| Verdict | Effect |
|---------|--------|
| `PolicyVerdict.Allow` | Nothing happens |
| `PolicyVerdict.SuppressEmbeds` | The message stays, its embeds are hidden |
| `PolicyVerdict.Remove(warning)` | The message is deleted and the warning posted in its place |
| `PolicyVerdict.Ban(announcement)` | The author is banned by `BotTrap`, which deletes their recent messages and posts the announcement |

`MessageModerator` asks every policy and acts on the strictest verdict. Between equally strict verdicts, the policy registered first wins. Bots and team members are exempt from every policy, and direct messages aren't moderated.

| Policy | Rule |
|--------|------|
| `InviteLinkPolicy` | No Discord invite links |
| `NewMemberMediaPolicy` | Unverified members can't post links, attachments or embeds during their first 12 hours |
| `LivestreamEmbedPolicy` | Embeds are suppressed in the livestreams channel |
| `BotTrapPolicy` | Whoever posts in the bot trap channel is banned |

To add a rule, write a policy and register it in `Startup.cs` after the others, in the order it should be asked:

```csharp
public class CapsLockPolicy : MessageContentPolicy
{
    public override PolicyVerdict Evaluate(IMessage message, ITextChannel channel) =>
        message.Content.Length > 20 && message.Content == message.Content.ToUpperInvariant()
            ? PolicyVerdict.Remove($"{message.Author.Mention}, please don't shout.")
            : PolicyVerdict.Allow;
}
```

```csharp
.AddTransient<MessageContentPolicy, CapsLockPolicy>()
```

## Settings

Values that someone running Saphira may want to change belong in `config.json`, not in constants. Each section of `config.json` is a class in `Saphira.Core.Settings` and a property of `Configuration`, which can be injected anywhere. Keys are lowercase snake_case: give every property `[ConfigurationKeyName("snake_case_name")]`; a test checks that none is missing.

Use it like this:

```csharp
public class TracksCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "tracks";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    [SlashCommand(Name, "List the tracks of a collection")]
    public async Task HandleCommand(/* ... */)
    {
        // ...
    }
}
```

- Give every setting a default in its class, so `config.json` only needs what differs. Show the default in `config.example.json` too; a test checks that both agree.
- Lists can't have defaults. The configuration binder adds the configured items to the default ones instead of replacing them.
- Check values that would break Saphira in `Startup.ValidateConfiguration`, e.g. a page size of 0. Name the setting by its dotted key, such as `commands.per_command.tracks.entries_per_page`.
- Settings of a single command go into `commands.per_command` under the command's name; read them with `configuration.Commands.For(Name)`.

Limits set by Discord or the Saphi API, ids and texts stay constants.

## Tests

Every assembly has a test project of the same name with a `.Tests` suffix under `tests/`, e.g. `tests/Saphira.Saphi.Api.Tests` for `src/Saphira.Saphi.Api`. The tests use [NUnit](https://nunit.org) and mock with [Moq](https://github.com/devlooped/moq).

```bash
dotnet test Saphira.sln                          # everything
dotnet test tests/Saphira.Saphi.Api.Tests        # one assembly
```

Keep code testable along these lines:

- Take the clock from `TimeProvider`, never from `DateTime.Now` or `DateTimeOffset.UtcNow`. It is registered as a singleton; tests pass a `FakeTimeProvider` and move it forward with `Advance`, e.g. to let a cooldown or a card's controls expire.
- Work with Discord's interfaces (`IUser`, `IGuildUser`, `IMessage`, `ITextChannel`, `IPresence`, `IComponentInteraction`) rather than the `Socket…` classes, which can't be created or mocked. Look a member's roles up with `GuildMember.GetRoles`.
- Key users by id, not by object: the same user can arrive as different objects.
- Keep decisions apart from Discord calls. Subscribers and cronjobs only deliver; what to do is decided by a plain class, e.g. the `MessageContentPolicy` classes for moderation, `LivestreamAnnouncement` and `StreamingRoleRule` for streams, `SubmissionFeed` and `RecentSubmissionCardBuilder` for the submission feed.
- Mock the Saphi API through `ISaphiApiClient`. To test `SaphiApiClient` itself, give it an `HttpClient` over a mocked `HttpMessageHandler` (see `FakeSaphiApi`).
- Register services in `Startup.BuildServiceProvider`. `Saphira.Tests` builds the real container from it, without connecting to Discord, and checks that every cronjob, event subscriber, value provider and command module can be created, so a missing registration fails a test instead of the bot. The container also validates itself when it is built.

The emote mappers read `resources/*.json` from the output directory, so a test project that formats emotes copies those files, as `Saphira.Discord.Interaction.Tests` does.

### Coverage

Coverage is collected by [coverlet](https://github.com/coverlet-coverage/coverlet), which every test project references, and merged into one report by [ReportGenerator](https://reportgenerator.io), a local tool:

```bash
dotnet tool restore                                                          # once, installs ReportGenerator
dotnet test Saphira.sln --settings coverage.runsettings --results-directory coverage
dotnet reportgenerator -reports:"coverage/*/coverage.cobertura.xml" -targetdir:coverage-report -reporttypes:"Html;TextSummary"
```

Open `coverage-report/index.html` for the report, line by line. Delete `coverage/` before a new run, or the old results are merged in as well. Both folders are ignored by git.

`coverage.runsettings` leaves out the thin Discord layer: `Program.cs`, the slash commands (`*Command.cs` in `SlashCommand/`), the event subscribers (`*EventSubscriber.cs`) and the cronjobs (`*Cronjob.cs`). They only hand Discord over to logic that is tested on its own, so keep them thin: logic that grows there isn't counted. To leave out anything else, mark it `[ExcludeFromCodeCoverage]`.
