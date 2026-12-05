using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;
using System.Reflection;

namespace Saphira.Discord.Interaction.SlashCommand;

public class HelpCommand(IServiceProvider serviceProvider, PaginationComponentHandler paginationComponentHandler) : BaseCommand
{
    private readonly IMessageLogger _logger = serviceProvider.GetRequiredService<IMessageLogger>();

    // three rows of three inline fields
    private const int CommandsPerPage = 9;

    private const int MaxFieldNameLength = 256;
    private const int MaxFieldLength = 1024;

    private record CommandHelp(string Name, string Description, SlashCommandMetadata Metadata, CommandGroup Group);

    private record CommandGroup(string Name, string Emoji);

    private static readonly CommandGroup Saphi = new("Saphi", "🏁");
    private static readonly CommandGroup General = new("General", "💬");
    private static readonly CommandGroup Team = new("Team", "🛠️");

    // the order the groups are listed in
    private static readonly CommandGroup[] Groups = [Saphi, General, Team];

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata("/help");
    }

    [SlashCommand("help", "Receive a DM with all available commands")]
    public async Task HandleCommand()
    {
        // ephemeral, so the help can fall back to this reply when the DM fails without posting it in the channel
        await DeferAsync(ephemeral: true);

        // each group's commands next to each other
        var commands = CollectCommands()
            .OrderBy(c => Array.IndexOf(Groups, c.Group))
            .ThenBy(c => c.Name)
            .ToList();

        var page = await new PaginatedCardBuilder<CommandHelp>(paginationComponentHandler)
            .WithPageSize(CommandsPerPage)
            .WithItems(commands)
            .WithEmbedRenderer(RenderPage)
            .WithOwner(Context.User.Id)
            .BuildAsync();

        try
        {
            var dmChannel = await Context.User.CreateDMChannelAsync();
            await dmChannel.SendMessageAsync(embed: page.Embed, components: page.Components);
            await FollowupAsync("You received the command help via DM.", ephemeral: true);
        }
        catch (Exception ex)
        {
            // usually DMs from server members are turned off; the help then comes as this reply instead
            _logger.Log(LogSeverity.Warning, "Saphira", $"Failed to DM the command help to {Context.User.GlobalName} ({Context.User.Id}), replying instead: {ex.Message}");
            await FollowupAsync(embed: page.Embed, components: page.Components, ephemeral: true);
        }
    }

    /// <summary>One page: a field per command, three side by side, marked with its group's emoji.</summary>
    private static EmbedBuilder RenderPage(Pagination.PageView<CommandHelp> page)
    {
        // the legend names only the groups on this page
        var legend = string.Join(" · ", Groups
            .Where(g => page.Items.Any(c => c.Group == g))
            .Select(g => $"{g.Emoji} {g.Name}"));

        var embed = new EmbedBuilder()
            .WithColor(CardColor.Primary)
            .WithTitle("📖 Commands")
            .WithDescription(legend);

        foreach (var command in page.Items)
        {
            embed.AddField(
                Truncate($"{command.Group.Emoji} /{command.Name}", MaxFieldNameLength),
                Truncate(Describe(command), MaxFieldLength),
                inline: true);
        }

        return embed;
    }

    private static string Describe(CommandHelp command)
    {
        var lines = new List<string> { command.Description };

        if (command.Metadata.Example != null && command.Metadata.Example != $"/{command.Name}")
        {
            lines.Add(MessageTextFormat.Subtext($"Example: {MessageTextFormat.Code(command.Metadata.Example)}"));
        }

        if (command.Metadata.Notes != null)
        {
            lines.Add(MessageTextFormat.Subtext(command.Metadata.Notes));
        }

        return string.Join("\n", lines);
    }

    private static string Truncate(string text, int maxLength) =>
        text.Length <= maxLength ? text : $"{text[..(maxLength - 1)]}…";

    private List<CommandHelp> CollectCommands()
    {
        var commands = new List<CommandHelp>();
        var commandTypes = Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => typeof(BaseCommand).IsAssignableFrom(t) && !t.IsAbstract);

        foreach (var commandType in commandTypes)
        {
            if (ActivatorUtilities.CreateInstance(serviceProvider, commandType) is not BaseCommand commandInstance)
            {
                continue;
            }

            // We assume every class has only method that has the SlashCommand attribute
            // The module structure of Discord.NET allows multiple slash commands per module but I find this too messy
            // I prefer having one slash command per module :)
            var slashCommandAttribute = commandType.GetMethods()
                .Select(m => m.GetCustomAttribute<SlashCommandAttribute>())
                .FirstOrDefault(a => a != null);

            if (slashCommandAttribute == null)
            {
                continue;
            }

            var group = commandType.GetCustomAttribute<RequireTeamMemberRole>() != null ? Team
                : typeof(SaphiCommand).IsAssignableFrom(commandType) ? Saphi
                : General;

            commands.Add(new CommandHelp(slashCommandAttribute.Name, slashCommandAttribute.Description, commandInstance.GetMetadata(), group));
        }

        return commands;
    }
}
