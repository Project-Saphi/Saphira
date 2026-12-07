using Discord.Interactions;
using Saphira.Core;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class PaintjobsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration)
    : CosmeticCommand(client, catalog, paginationComponentHandler)
{
    private const string Name = "paintjobs";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/paintjobs kart:Kart",
            $"{EntriesPerPage} paintjobs per page, with their author, the kart type they fit and how to unlock them"
        );
    }

    [SlashCommand(Name, "List the paintjobs players can apply on their karts")]
    public async Task HandleCommand(
        [Summary(description: "Only paintjobs that fit this kart type")]
        [Autocomplete(typeof(GenericAutocompleteHandler<KartTypeValueProvider>))] int? kart = null
        )
    {
        await DeferAsync();

        var kartTypes = (await Catalog.GetKartTypesAsync()).ToDictionary(k => k.Id, k => k.Name);
        string? kartTypeName = null;

        if (kart.HasValue && kartTypes.Count == 0)
        {
            await FollowupApiErrorAsync("the kart types", null);
            return;
        }

        if (kart.HasValue && !kartTypes.TryGetValue(kart.Value, out kartTypeName))
        {
            await FollowupErrorAsync($"There is no kart type with ID {kart}.");
            return;
        }

        await FollowupCosmeticsAsync(
            await Client.GetPaintjobsAsync(),
            p => !kart.HasValue || p.KartTypeId == kart.Value,
            "Paintjob",
            "paintjobs",
            "🎨 Paintjobs",
            kartTypeName,
            EntriesPerPage,
            p => kart.HasValue ? null : kartTypes.TryGetValue(p.KartTypeId, out var name) ? $"Fits the {MessageTextFormat.Bold(SaphiFormat.Escape(name))}" : null);
    }
}
