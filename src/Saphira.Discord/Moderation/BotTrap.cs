using Discord;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Discord.Messaging;
using System.Collections.Concurrent;

namespace Saphira.Discord.Moderation;

/// <summary>Bans whoever <see cref="Policy.BotTrapPolicy"/> caught and announces it in the trap channel.</summary>
public class BotTrap(Configuration configuration, IMessageLogger logger, TimeProvider time)
{
    /// <summary>A bot often posts several messages at once; only the first bans, the ban deletes the others.</summary>
    private static readonly TimeSpan BanWindow = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<ulong, DateTimeOffset> _recentBans = [];

    public async Task BanAsync(IMessage message, ITextChannel channel, string announcement)
    {
        var author = message.Author;
        var now = time.GetUtcNow();

        foreach (var (userId, bannedAt) in _recentBans)
        {
            if (now - bannedAt >= BanWindow)
            {
                _recentBans.TryRemove(userId, out _);
            }
        }

        var deleteMessageDays = configuration.BotTrap.DeleteMessageDays;

        if (!_recentBans.TryAdd(author.Id, now))
        {
            // the ban only deletes past messages when asked to, so the others are deleted by hand
            if (deleteMessageDays == 0)
            {
                await DeleteAsync(message);
            }

            return;
        }

        try
        {
            await channel.Guild.AddBanAsync(author, deleteMessageDays, $"Posted in the bot trap channel #{channel.Name}");
        }
        catch (Exception ex)
        {
            _recentBans.TryRemove(author.Id, out _);
            logger.Log(LogSeverity.Error, "Saphira", $"Failed to ban {author.Username} ({author.Id}) for posting in the bot trap channel #{channel.Name}: {ex.Message}");
            await DeleteAsync(message);
            return;
        }

        logger.Log(LogSeverity.Info, "Saphira", $"Banned {author.Username} ({author.Id}) for posting in the bot trap channel #{channel.Name}");

        if (deleteMessageDays == 0)
        {
            await DeleteAsync(message);
        }

        try
        {
            await channel.SendMessageAsync(embed: new WarningAlertEmbedBuilder(announcement).Build());
        }
        catch (Exception ex)
        {
            // the ban stands; only the announcement is missing, e.g. without permission to post in the channel
            logger.Log(LogSeverity.Error, "Saphira", $"Failed to announce the ban of {author.Username} ({author.Id}) in the bot trap channel #{channel.Name}: {ex.Message}");
        }
    }

    private async Task DeleteAsync(IMessage message)
    {
        try
        {
            await message.DeleteAsync();
        }
        catch (Exception ex)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Failed to delete message {message.Id} in the bot trap channel: {ex.Message}");
        }
    }
}
