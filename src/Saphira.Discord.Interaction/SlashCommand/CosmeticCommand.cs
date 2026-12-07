using Discord;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Api.Response;
using Saphira.Saphi.Core;
using Saphira.Saphi.Core.Entity.Cosmetic;
using Saphira.Saphi.Core.Entity.Reference;

namespace Saphira.Discord.Interaction.SlashCommand;

/// <summary>
/// What the cosmetics commands share: /paintjobs, /skins and /wheels page through a list of cosmetics like /tracks,
/// /paintjob, /skin and /wheel show one of them like /track.
/// </summary>
public abstract class CosmeticCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler) : SaphiCommand(client, catalog)
{
    /// <param name="result">The cosmetics as the API returned them.</param>
    /// <param name="include">Which of them to list.</param>
    /// <param name="kind">What one of them is called, e.g. "Skin".</param>
    /// <param name="plural">What they are called, e.g. "skins".</param>
    /// <param name="title">The card's title, with its icon.</param>
    /// <param name="filterName">What the list was narrowed to, e.g. a character, or null.</param>
    /// <param name="detail">A line about what one of them applies to or looks like, or null.</param>
    protected async Task FollowupCosmeticsAsync<T>(
        SaphiApiResult<SaphiApiResponse<T>> result,
        Func<T, bool> include,
        string kind,
        string plural,
        string title,
        string? filterName,
        int pageSize,
        Func<T, string?> detail) where T : Cosmetic
    {
        if (!result.Success || result.Response == null)
        {
            await FollowupApiErrorAsync($"the {plural}", result.ErrorMessage);
            return;
        }

        var cosmetics = result.Response.Data
            .Where(include)
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.Id)
            .ToList();

        if (cosmetics.Count == 0)
        {
            await FollowupWarningAsync(filterName != null ? $"There are no {plural} for {Bold(SaphiFormat.Escape(filterName))} yet." : $"There are no {plural} yet.");
            return;
        }

        var unlockables = await Catalog.GetUnlockablesAsync();

        var card = await new PaginatedCardBuilder<T>(paginationComponentHandler)
            .WithPageSize(pageSize)
            .WithItems(cosmetics)
            .WithEmbedRenderer(page =>
            {
                var embed = new EmbedBuilder()
                    .WithColor(CardColor.Primary)
                    .WithTitle(title)
                    .WithDescription(SaphiFormat.Dotted(filterName != null ? SaphiFormat.Escape(filterName) : null, $"{page.TotalItems} {plural}"));

                foreach (var cosmetic in page.Items)
                {
                    embed.AddField(DisplayName(cosmetic, kind, EmbedFieldBuilder.MaxFieldNameLength), CosmeticFormat.Describe(cosmetic, kind, detail(cosmetic), unlockables), inline: true);
                }

                return embed;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    /// <param name="result">The cosmetics as the API returned them.</param>
    /// <param name="id">The one to show.</param>
    /// <param name="kind">What one of them is called, e.g. "Skin".</param>
    /// <param name="plural">What they are called, e.g. "skins".</param>
    /// <param name="sitePath">Its type in the address of its page on the site, e.g. "skin".</param>
    /// <param name="details">Lines about what it applies to or looks like.</param>
    /// <param name="defaultOf">Which of its kind a character starts with.</param>
    protected async Task FollowupCosmeticAsync<T>(
        SaphiApiResult<SaphiApiResponse<T>> result,
        int id,
        string kind,
        string plural,
        string sitePath,
        Func<T, IEnumerable<string>> details,
        Func<Character, int?> defaultOf) where T : Cosmetic
    {
        if (!result.Success || result.Response == null)
        {
            await FollowupApiErrorAsync($"the {plural}", result.ErrorMessage);
            return;
        }

        var cosmetic = result.Response.Data.FirstOrDefault(c => c.Id == id);

        if (cosmetic == null)
        {
            await FollowupErrorAsync($"There is no {kind.ToLowerInvariant()} with ID {id}.");
            return;
        }

        var unlockables = await Catalog.GetUnlockablesAsync();
        var defaultFor = (await Catalog.GetCharactersAsync())
            .Where(c => defaultOf(c) == cosmetic.Id)
            .Select(c => c.Name)
            .ToList();

        var detailLines = details(cosmetic).ToList();

        if (SaphiTimestamp.Parse(cosmetic.CreatedAt) is { } createdAt)
        {
            detailLines.Add($"{MessageTextFormat.Bold("Added")}: {MessageTextFormat.ShortDate(createdAt)}");
        }

        var embed = new EmbedBuilder()
            .WithColor(CardColor.Primary)
            .WithTitle(DisplayName(cosmetic, kind, EmbedBuilder.MaxTitleLength))
            .WithUrl(Client.ToAbsoluteUrl($"/cosmetics/{sitePath}/{cosmetic.Id}"))
            .WithDescription(!string.IsNullOrWhiteSpace(cosmetic.Author) ? $"by {MessageTextFormat.Bold(SaphiFormat.Escape(cosmetic.Author))}" : MessageTextFormat.Italic("unknown author"))
            .AddField("📋 Details", EmbedLayout.Column(detailLines), inline: true)
            .AddField("🔑 Unlock", CosmeticFormat.Unlock(cosmetic, unlockables), inline: true);

        if (defaultFor.Count > 0)
        {
            embed.AddField("⭐ Default for", EmbedLayout.Column(defaultFor.Select(SaphiFormat.Escape)), inline: true);
        }

        if (Client.ToAbsoluteUrl(cosmetic.ThumbnailUrl) is { } thumbnailUrl)
        {
            embed.WithImageUrl(thumbnailUrl);
        }

        embed.WithFooter($"{kind} #{cosmetic.Id}");

        await FollowupEmbedAsync(embed.Build());
    }

    /// <summary>
    /// The cosmetic's name, escaped and cut to <paramref name="maxLength"/>; its kind and id when it has none, since
    /// Discord refuses a field without a name.
    /// </summary>
    private static string DisplayName(Cosmetic cosmetic, string kind, int maxLength)
    {
        var name = string.IsNullOrWhiteSpace(cosmetic.Name) ? $"{kind} #{cosmetic.Id}" : SaphiFormat.Escape(cosmetic.Name);
        return name.Length <= maxLength ? name : name[..(maxLength - 1)] + "…";
    }
}
