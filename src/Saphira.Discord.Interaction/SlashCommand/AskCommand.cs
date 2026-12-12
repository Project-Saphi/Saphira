using Discord;
using Discord.Interactions;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Interaction.Wiki;
using Saphira.Saphi.Api;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class AskCommand(ISaphiApiClient client, SaphiCatalog catalog) : SaphiCommand(client, catalog)
{
    /// <summary>The best section and up to two related ones.</summary>
    private const int MaxResults = 3;

    /// <summary>The longest search the Saphi API accepts.</summary>
    private const int MaxQuestionLength = 200;

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/ask does 60 fps add input lag?",
            "Finds the section of the wiki or the installation guide that fits best. Keywords work too"
        );
    }

    [SlashCommand("ask", "Search the Saphi wiki for an answer")]
    public async Task HandleCommand(
        [Summary(description: "A question or keywords")]
        [MaxLength(MaxQuestionLength)] string question
        )
    {
        await DeferAsync();

        var result = await Client.SearchWikiAsync(question, perPage: MaxResults);

        if (!result.Success || result.Response == null)
        {
            await FollowupErrorAsync($"Failed to search the wiki: {result.ErrorMessage ?? "Unknown error"}");
            return;
        }

        await FollowupEmbedAsync(new WikiAnswerBuilder(Client).Build(question, result.Response.Data));
    }
}
