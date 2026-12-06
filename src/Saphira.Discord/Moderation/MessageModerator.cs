using Discord;
using Saphira.Core;
using Saphira.Discord.Core.Entity.Guild.Member;

namespace Saphira.Discord.Moderation;

/// <summary>
/// Moderates a message posted in a server channel by its <see cref="MessageContentPolicy"/>s. Bots and the team are left
/// alone. Every policy is asked and the strictest verdict wins; between equally strict ones, the first policy does.
/// </summary>
public class MessageModerator(IEnumerable<MessageContentPolicy> policies, Configuration configuration)
{
    private readonly List<MessageContentPolicy> _policies = [.. policies];

    public ModerationDecision Decide(IMessage message)
    {
        if (message.Author.IsBot || GuildMember.IsTeamMember(message.Author, configuration.Roles) || message.Channel is not ITextChannel channel)
        {
            return ModerationDecision.None;
        }

        var decision = ModerationDecision.None;

        foreach (var policy in _policies)
        {
            var verdict = policy.Evaluate(message, channel);

            if (verdict.Action > decision.Action)
            {
                decision = new ModerationDecision(verdict.Action, verdict.Warning, policy.Name);
            }
        }

        return decision;
    }
}
