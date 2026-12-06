using Discord;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Moderation;

/// <summary>Direct messages to Saphira are copied to a log channel, so the team sees what people send the bot.</summary>
public static class DirectMessageLog
{
    public static bool ShouldLog(IMessage message) =>
        message.Channel is IDMChannel && !message.Author.IsBot;

    /// <summary>Who sent it, the message quoted, and a link to every attachment.</summary>
    public static string Format(IMessage message)
    {
        var content = new List<string>
        {
            $"DM received by {message.Author.Mention} (`{message.Author.GlobalName}` - `{message.Author.Id}`)",
            MessageTextFormat.BlockQuote(message.Content)
        };

        if (message.Attachments.Count > 0)
        {
            content.Add("");
            content.Add("Attachments:");
            content.AddRange(message.Attachments.Select(a => $"[{a.Filename}]({a.Url})"));
        }

        return string.Join('\n', content);
    }
}
