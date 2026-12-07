using Discord.Interactions;
using Saphira.Core;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class WheelsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration)
    : CosmeticCommand(client, catalog, paginationComponentHandler)
{
    private const string Name = "wheels";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/wheels",
            $"{EntriesPerPage} wheels per page, with their author, their effects and how to unlock them"
        );
    }

    [SlashCommand(Name, "List the wheels players can put on their karts")]
    public async Task HandleCommand()
    {
        await DeferAsync();

        await FollowupCosmeticsAsync(
            await Client.GetWheelsAsync(),
            _ => true,
            "Wheels",
            "wheels",
            "🛞 Wheels",
            null,
            EntriesPerPage,
            w => CosmeticFormat.Effect(w.Effect));
    }
}
