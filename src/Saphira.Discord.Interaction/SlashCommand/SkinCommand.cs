using Discord.Interactions;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Messaging.EmoteMapper;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class SkinCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler)
    : CosmeticCommand(client, catalog, paginationComponentHandler)
{
    private const string Name = "skin";

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/skin Doberman Tiny",
            "Thumbnail, author, character and unlock condition of a skin. Use /skins to list them"
        );
    }

    [SlashCommand(Name, "Show the details of a skin")]
    public async Task HandleCommand(
        [Summary(description: "The skin")]
        [Autocomplete(typeof(GenericAutocompleteHandler<SkinValueProvider>))] int skin
        )
    {
        await DeferAsync();

        var characters = (await Catalog.GetCharactersAsync()).ToDictionary(c => c.Id, c => c.Name);

        await FollowupCosmeticAsync(
            await Client.GetSkinsAsync(),
            skin,
            "Skin",
            "skins",
            "skin",
            s => characters.TryGetValue(s.CharacterId, out var name)
                ? [$"{MessageTextFormat.Bold("Character")}: {SaphiFormat.Join(CharacterEmoteMapper.MapCharacterToEmote(name), SaphiFormat.Escape(name))}"]
                : [],
            c => c.DefaultSkinId);
    }
}
