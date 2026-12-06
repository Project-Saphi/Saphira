namespace Saphira.Discord.Moderation;

/// <summary>What to do with a message, and which policy asked for it.</summary>
public record ModerationDecision(MessageAction Action, string? Warning = null, string? Policy = null)
{
    public static readonly ModerationDecision None = new(MessageAction.Allow);

    public bool Remove => Action == MessageAction.Remove;

    public bool SuppressEmbeds => Action == MessageAction.SuppressEmbeds;

    public bool Ban => Action == MessageAction.Ban;
}
