using Discord.Interactions;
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
public class PaintjobCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler)
    : CosmeticCommand(client, catalog, paginationComponentHandler)
{
    private const string Name = "paintjob";

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/paintjob Crash Blue",
            "Thumbnail, author, kart type and unlock condition of a paintjob. Use /paintjobs to list them"
        );
    }

    [SlashCommand(Name, "Show the details of a paintjob")]
    public async Task HandleCommand(
        [Summary(description: "The paintjob")]
        [Autocomplete(typeof(GenericAutocompleteHandler<PaintjobValueProvider>))] int paintjob
        )
    {
        await DeferAsync();

        var kartTypes = (await Catalog.GetKartTypesAsync()).ToDictionary(k => k.Id, k => k.Name);

        await FollowupCosmeticAsync(
            await Client.GetPaintjobsAsync(),
            paintjob,
            "Paintjob",
            "paintjobs",
            "paintjob",
            p => kartTypes.TryGetValue(p.KartTypeId, out var name) ? [$"{MessageTextFormat.Bold("Fits")}: {SaphiFormat.Escape(name)}"] : [],
            c => c.DefaultPaintjobId);
    }
}
