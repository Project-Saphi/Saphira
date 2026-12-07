using Discord.Interactions;
using Saphira.Core;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging.EmoteMapper;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class SkinsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration)
    : CosmeticCommand(client, catalog, paginationComponentHandler)
{
    private const string Name = "skins";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/skins character:Crash Bandicoot",
            $"{EntriesPerPage} skins per page, with their author, their character and how to unlock them"
        );
    }

    [SlashCommand(Name, "List the skins players can apply on their characters")]
    public async Task HandleCommand(
        [Summary(description: "Only skins of this character")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CharacterValueProvider>))] int? character = null
        )
    {
        await DeferAsync();

        var characters = (await Catalog.GetCharactersAsync()).ToDictionary(c => c.Id, c => c.Name);
        string? characterName = null;

        if (character.HasValue && characters.Count == 0)
        {
            await FollowupApiErrorAsync("the characters", null);
            return;
        }

        if (character.HasValue && !characters.TryGetValue(character.Value, out characterName))
        {
            await FollowupErrorAsync($"There is no character with ID {character}.");
            return;
        }

        await FollowupCosmeticsAsync(
            await Client.GetSkinsAsync(),
            s => !character.HasValue || s.CharacterId == character.Value,
            "Skin",
            "skins",
            "🎭 Skins",
            characterName,
            EntriesPerPage,
            s => character.HasValue ? null : characters.TryGetValue(s.CharacterId, out var name)
                ? SaphiFormat.Join(CharacterEmoteMapper.MapCharacterToEmote(name), SaphiFormat.Escape(name))
                : null);
    }
}
