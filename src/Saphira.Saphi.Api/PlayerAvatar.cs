namespace Saphira.Saphi.Api;

/// <summary>
/// A player's picture for cards and embeds: their Saphi profile picture, or else one of Discord's default avatars.
/// The default is picked from the player id, so a player always gets the same colour and players next to each other differ.
/// </summary>
public class PlayerAvatar(ISaphiApiClient client)
{
    /// <summary>Discord serves its default avatars in this many colours, at <c>embed/avatars/0.png</c> to <c>5.png</c>.</summary>
    private const int DefaultAvatarCount = 6;

    /// <summary>The player's avatar. Only the profile carries it, so this costs a (cached) profile lookup.</summary>
    public async Task<string> GetUrlAsync(int playerId)
    {
        var profile = (await client.GetPlayerProfileAsync(playerId)).Response?.Data.FirstOrDefault();
        return Resolve(playerId, profile?.AvatarUrl);
    }

    /// <summary>The avatar from a profile already at hand.</summary>
    public string Resolve(int playerId, string? avatarPath) =>
        client.ToAbsoluteUrl(avatarPath) ?? Default(playerId);

    public static string Default(int playerId) =>
        $"https://cdn.discordapp.com/embed/avatars/{Math.Abs(playerId % DefaultAvatarCount)}.png";
}
