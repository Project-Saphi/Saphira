using Saphira.Discord.Messaging;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Core.Entity.User;

namespace Saphira.Discord.Interaction.SlashCommand;

/// <summary>
/// A command that reads from the Saphi API. Each lookup helper reports its own failure to the user
/// and returns null, so a command can simply stop when it gets null back.
/// </summary>
public abstract class SaphiCommand(ISaphiApiClient client, SaphiCatalog catalog) : BaseCommand
{
    public const string LinkHint = "Your Discord account isn't linked to a Saphi profile yet. Run `/verify` to see how to link it, or pick a player.";

    protected ISaphiApiClient Client => client;
    protected SaphiCatalog Catalog => catalog;
    protected PlayerAvatar Avatar { get; } = new(client);

    /// <summary>
    /// The given player, or the player whose Saphi profile is linked to the Discord account running the command.
    /// </summary>
    protected async Task<Player?> ResolvePlayerAsync(int? playerId)
    {
        var result = playerId.HasValue
            ? await client.SearchPlayersAsync(id: playerId.Value)
            : await client.SearchPlayersAsync(discordId: Context.User.Id);

        if (!result.Success || result.Response == null)
        {
            await FollowupErrorAsync($"Failed to look up the player: {result.ErrorMessage ?? "Unknown error"}");
            return null;
        }

        var player = playerId.HasValue
            ? result.Response.Data.FirstOrDefault(p => p.Id == playerId.Value)
            : result.Response.Data.FirstOrDefault();

        if (player == null)
        {
            await (playerId.HasValue
                ? FollowupErrorAsync($"There is no player with ID {playerId.Value}.")
                : FollowupInfoAsync(LinkHint));
        }

        return player;
    }

    protected async Task<Track?> GetTrackAsync(int trackId)
    {
        var result = await client.GetTrackAsync(trackId);

        if (result.Success && result.Response?.Data.FirstOrDefault() is { } track)
        {
            return track;
        }

        await FollowupErrorAsync(result.IsNotFound || result.Success
            ? $"There is no track with ID {trackId}."
            : $"Failed to retrieve the track: {result.ErrorMessage ?? "Unknown error"}");

        return null;
    }

    /// <summary>"Time Trial · Saphi"-style scope line shared by every standings card.</summary>
    protected async Task<string> DescribeScopeAsync(int? gameModeId, int? collectionId)
    {
        var gameMode = await catalog.GetGameModeAsync(gameModeId);
        var collection = await catalog.GetCollectionNameAsync(collectionId);
        return $"{gameMode.Name} · {collection}";
    }

    protected Task FollowupApiErrorAsync(string what, string? errorMessage) =>
        FollowupErrorAsync($"Failed to retrieve {what}: {errorMessage ?? "Unknown error"}");

    protected static string Bold(string text) => MessageTextFormat.Bold(text);
}
