using Discord;
using Discord.Interactions;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.User;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;
using System.Globalization;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired(15)]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class AchievementsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler) : SaphiCommand(client, catalog)
{
    private const string CollectionSwitcher = "collection";

    /// <summary>The stats of one mode and collection, or why they couldn't be loaded.</summary>
    private record StatsPage(UserProfile? Profile, GameMode Mode, string CollectionName, string? Error);

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/achievements Niikasd",
            "Shows your own stats when no player is given. Switch game mode and collection below the stats"
        );
    }

    [SlashCommand("achievements", "Show a player's stats and achievements")]
    public async Task HandleCommand(
        [Summary(description: "The player (default: you)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<PlayerValueProvider>))] int? player = null,
        [Summary(description: "Game mode (default: Time Trial)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<GameModeValueProvider>))] int? mode = null,
        [Summary(description: "Track collection (default: Saphi Tracks)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CollectionValueProvider>))] int? collection = null
        )
    {
        await DeferAsync();

        var playerData = await ResolvePlayerAsync(player);

        if (playerData == null)
        {
            return;
        }

        var modes = await Catalog.GetRankedGameModesAsync();
        var collections = await Catalog.GetCollectionsAsync();
        var initialMode = await Catalog.GetGameModeAsync(mode);
        var initialCollection = await Catalog.GetCollectionAsync(collection);

        var modeOptions = modes.Select(m => new CardViewOption(m.Id.ToString(), m.Name, Emote: SaphiIcons.GameMode(m)));
        var collectionOptions = collections
            .Select(c => new CardViewOption(c.Id.ToString(), c.DisplayName, Emote: SaphiIcons.Collection(c)))
            .ToList();

        // each switch loads the stats of the chosen mode and collection; the API client caches them
        async Task<PageResult<StatsPage>> FetchAsync(PageRequest request)
        {
            var modeId = int.TryParse(request.View, out var m) ? m : initialMode.Id;
            var collectionId = int.TryParse(request.Get(CollectionSwitcher), out var c) ? c : initialCollection?.Id;
            var result = await Client.GetPlayerProfileAsync(playerData.Id, collectionId, modeId);
            var profile = result.Response?.Data.FirstOrDefault();

            var gameMode = await Catalog.GetGameModeAsync(result.Response?.Meta.GameModeId ?? modeId);
            var collectionName = await Catalog.GetCollectionNameAsync(result.Response?.Meta.CollectionId ?? collectionId);
            var error = result.Success && profile != null
                ? null
                : $"The player's stats couldn't be loaded{(result.ErrorMessage != null ? $": {result.ErrorMessage}" : ".")}";

            return new PageResult<StatsPage>([new StatsPage(profile, gameMode, collectionName, error)], 1);
        }

        // one page whose content the switchers change; anyone may switch them, as the message is public
        var card = await new PaginatedCardBuilder<StatsPage>(paginationComponentHandler)
            .WithFetch(FetchAsync)
            .WithViews("Game mode", modeOptions, initialMode.Id.ToString())
            .WithSwitcher(CollectionSwitcher, "Collection", _ => collectionOptions, initialCollection?.Id.ToString())
            .WithEmbedRenderer(page => Render(page.Items[0], playerData.Name))
            .BuildAsync();

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    private EmbedBuilder Render(StatsPage page, string playerName)
    {
        var profile = page.Profile;

        if (profile == null)
        {
            return new EmbedBuilder()
                .WithColor(CardColor.Error)
                .WithTitle(playerName)
                .WithDescription($"{SaphiFormat.Dotted(page.Mode.Name, page.CollectionName)}\n\n{page.Error}");
        }

        var stats = profile.Stats;

        var details = SaphiFormat.Dotted(
            !string.IsNullOrEmpty(profile.Country?.Name) ? $"{SaphiFormat.Country(profile.Country.Name)} {profile.Country.Name}" : null,
            page.Mode.Name,
            page.CollectionName);

        var performance = new List<string>
        {
            Stat("First Places", $"{stats.FirstPlaces:N0}"),
            Stat("Podiums", $"{stats.PodiumFinishes:N0}"),
            Stat("Points", $"{stats.TotalPoints:N0}"),
            Stat("Course Points", $"{stats.CoursePoints:N0}"),
            Stat("Lap Points", $"{stats.LapPoints:N0}")
        };

        if (!page.Mode.IsScoredInPoints && !string.IsNullOrWhiteSpace(stats.TotalTimeFormatted))
        {
            performance.Add(Stat("Total Time", stats.TotalTimeFormatted));
        }

        var averages = new List<string>
        {
            Stat("Average Finish", stats.AverageFinish.ToString("F3", CultureInfo.InvariantCulture))
        };

        if (stats.AverageStandard > 0)
        {
            averages.Add(Stat("Average Rank", stats.AverageStandard.ToString("F3", CultureInfo.InvariantCulture)));
        }

        averages.Add(Stat("Average SR:PR", SaphiFormat.Percent(stats.AverageSrPr)));

        var activity = new List<string>
        {
            Stat("Completed Tracks", $"{stats.CompletedTracks} / {stats.TotalTracks}"),
            Stat("Submissions", $"{stats.TracksSubmitted:N0}"),
            Stat("First Submission", SaphiFormat.Date(stats.FirstSubmissionAt)),
            Stat("Last Submission", SaphiFormat.Relative(stats.LastSubmissionAt) is { Length: > 0 } last ? last : "–")
        };

        var favourites = new List<string>
        {
            Stat("Track", FormatMostPlayed(stats.MostPlayedTrack, item => SaphiFormat.Escape(item.Name))),
            Stat("Character", FormatMostPlayed(stats.MostPlayedCharacter, item => SaphiFormat.Join(SaphiFormat.Character(item.Name), item.Name))),
            Stat("Engine", FormatMostPlayed(stats.MostPlayedEngine, item => SaphiFormat.Join(SaphiFormat.Engine(item.Name), item.Name)))
        };

        // two rows of two columns, with an invisible full-width field between them as an empty line
        return new EmbedBuilder()
            .WithColor(CardColor.Primary)
            .WithTitle(profile.Name)
            .WithUrl(Client.ToAbsoluteUrl($"/user/profile/{profile.Id}"))
            .WithThumbnailUrl(Avatar.Resolve(profile.Id, profile.AvatarUrl))
            .WithDescription(details)
            .AddField("🏆 Performance", EmbedLayout.Column(performance), inline: true)
            .AddField("📈 Averages", EmbedLayout.Column(averages), inline: true)
            .WithEmptyLine()
            .AddField("📊 Activity", EmbedLayout.Column(activity), inline: true)
            .AddField("❤️ Most Played", EmbedLayout.Column(favourites), inline: true);
    }

    private static string Stat(string label, string value) => $"{MessageTextFormat.Bold(label)}: {value}";

    private static string FormatMostPlayed(MostPlayedItem? item, Func<MostPlayedItem, string> format) =>
        item == null ? "–" : $"{format(item)} ({item.SubmissionCount:N0}×)";
}
