using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Core.Security.Cooldown;
using Saphira.Discord.Core.Interaction.TypeConverter;

namespace Saphira.Discord.Core.Interaction;

public class InteractionHandler(IServiceProvider serviceProvider)
{
    private readonly Application _application = serviceProvider.GetRequiredService<Application>();
    private readonly InteractionService _interactionService = serviceProvider.GetRequiredService<InteractionService>();
    private readonly IMessageLogger _logger = serviceProvider.GetRequiredService<IMessageLogger>();
    private readonly CooldownService _cooldownService = serviceProvider.GetRequiredService<CooldownService>();

    public async Task InitializeAsync()
    {
        _interactionService.AddTypeConverter<IEmote>(new EmoteTypeConverter());

        foreach (var assembly in _application.LoadAssemblies())
        {
            _logger.Log(LogSeverity.Info, "Saphira", $"Loading interaction modules from {assembly.GetName().Name} ...");
            await _interactionService.AddModulesAsync(assembly, serviceProvider);
        }

        var totalModules = _interactionService.Modules.Count;
        _logger.Log(LogSeverity.Info, "Saphira", $"Loaded {totalModules} interaction module(s)");

        _interactionService.Log += LogAsync;
        _interactionService.InteractionExecuted += HandleInteractionExecuted;
    }

    /// <summary>Settles the cooldown and, when the command failed, logs why and tells the user.</summary>
    public async Task HandleInteractionExecuted(ICommandInfo commandInfo, IInteractionContext context, IResult result)
    {
        _cooldownService.SettleCooldown(context.Interaction.Id, keep: CommandRan(result));

        if (result.IsSuccess)
        {
            return;
        }

        _logger.Log(LogSeverity.Warning, "Saphira", $"Command '{commandInfo?.Name ?? "unknown"}' failed: {DescribeError(result)}");

        try
        {
            await InteractionResponder.RespondAsync(context.Interaction, UserMessage(result));
        }
        catch (Exception ex)
        {
            _logger.Log(LogSeverity.Error, "Saphira", $"Failed to send error response: {ex.Message}");
        }
    }

    /// <summary>Whether the command's code was run: it succeeded, threw, or reported failure itself.</summary>
    public static bool CommandRan(IResult result) =>
        result.IsSuccess || result.Error is InteractionCommandError.Exception or InteractionCommandError.Unsuccessful;

    /// <summary>Why a command failed, for the log.</summary>
    public static string DescribeError(IResult result) => result.Error switch
    {
        InteractionCommandError.UnmetPrecondition => result.ErrorReason,
        InteractionCommandError.UnknownCommand => "Unknown command.",
        InteractionCommandError.BadArgs => "Invalid arguments provided.",
        InteractionCommandError.Exception => $"Command exception: {result.ErrorReason}",
        InteractionCommandError.Unsuccessful => "Command could not be executed.",
        _ => "An unknown error occurred."
    };

    /// <summary>
    /// What the user is told. Only an unmet precondition is explained, e.g. a cooldown; anything else is the bot's
    /// fault and only described in the log.
    /// </summary>
    public static string UserMessage(IResult result) => result.Error == InteractionCommandError.UnmetPrecondition
        ? result.ErrorReason
        : "An error occurred while handling this interaction. See console log for more information.";

    private async Task LogAsync(LogMessage log)
    {
        _logger.Log(log);
    }
}
