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
public class WheelCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler)
    : CosmeticCommand(client, catalog, paginationComponentHandler)
{
    private const string Name = "wheel";

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/wheel N. Verted",
            "Thumbnail, author, effects and unlock condition of a set of wheels. Use /wheels to list them"
        );
    }

    [SlashCommand(Name, "Show the details of a set of wheels")]
    public async Task HandleCommand(
        [Summary(description: "The wheels")]
        [Autocomplete(typeof(GenericAutocompleteHandler<WheelsValueProvider>))] int wheels
        )
    {
        await DeferAsync();

        await FollowupCosmeticAsync(
            await Client.GetWheelsAsync(),
            wheels,
            "Wheels",
            "wheels",
            "wheel",
            w => CosmeticFormat.EffectLines(w.Effect) is { Count: > 0 } lines ? lines : [$"{MessageTextFormat.Bold("Effect")}: none"],
            c => c.DefaultWheelsId);
    }
}
