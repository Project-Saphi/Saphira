using Discord;
using Discord.WebSocket;
using Saphira.Core;
using Saphira.Core.Cronjob;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Discord.Messaging;
using Saphira.Saphi.Api;

namespace Saphira.Discord.Interaction.Cronjob;

/// <summary>
/// Posts new submissions to the feed channel. Which ones to post is up to <see cref="SubmissionFeed"/>,
/// what they look like up to <see cref="RecentSubmissionCardBuilder"/>; this only fetches and delivers.
/// </summary>
[AutoRegister]
public class SubmissionFeedCronjob(DiscordSocketClient discordClient, ISaphiApiClient saphiClient, SaphiCatalog catalog, Configuration configuration, IMessageLogger logger, TimeProvider time) : ICronjob
{
    /// <summary>
    /// How far back each run looks, comfortably more than one interval so nothing slips through. Runs are skipped
    /// while a slow one is still posting, so this also has to cover those; what was posted already is told apart by id.
    /// </summary>
    private const string LookBack = "10m";

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private readonly SubmissionFeed _feed = new(Interval, time);

    /// <summary>The scheduler starts a run every interval even while the last one is still posting; those runs are skipped.</summary>
    private readonly SemaphoreSlim _running = new(1, 1);

    public async Task ExecuteAsync()
    {
        if (!await _running.WaitAsync(TimeSpan.Zero))
        {
            logger.Log(LogSeverity.Verbose, "Saphira", "The previous submission feed run is still posting. Skipping this run.");
            return;
        }

        try
        {
            await PostNewSubmissionsAsync();
        }
        finally
        {
            _running.Release();
        }
    }

    private async Task PostNewSubmissionsAsync()
    {
        var guild = discordClient.Guilds.FirstOrDefault(g => g.Id == configuration.GuildId);

        if (guild == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Saphira is not in the server with ID {configuration.GuildId}. Unable to post new submissions");
            return;
        }

        var channel = guild.Channels.FirstOrDefault(c => c.Name == configuration.SubmissionFeedChannel);

        if (channel == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"No channel {configuration.SubmissionFeedChannel} exists. Unable to post new submissions");
            return;
        }

        if (channel is not ITextChannel textChannel)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"The channel {configuration.SubmissionFeedChannel} is not a text channel. Unable to post new submissions");
            return;
        }

        var result = await saphiClient.GetSubmissionsAsync(LookBack, perPage: 100, forceRefresh: true);

        if (!result.Success || result.Response == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Unable to fetch recent submissions: {result.ErrorMessage}");
            return;
        }

        var submissions = _feed.SelectUnposted(result.Response.Data);

        if (submissions.Count == 0)
        {
            logger.Log(LogSeverity.Verbose, "Saphira", "No new submissions found.");
            return;
        }

        logger.Log(LogSeverity.Verbose, "Saphira", $"Found {submissions.Count} new submission(s) to post");

        foreach (var submission in submissions)
        {
            try
            {
                var card = await new RecentSubmissionCardBuilder(saphiClient, catalog)
                    .WithSubmission(submission)
                    .BuildAsync();

                await textChannel.SendMessageAsync(components: card.ToMessage(), flags: MessageFlags.ComponentsV2, allowedMentions: AllowedMentions.None);
                _feed.MarkPosted(submission);
            }
            catch (Exception ex)
            {
                if (_feed.MarkFailed(submission))
                {
                    logger.Log(LogSeverity.Error, "Saphira", $"Failed to post submission #{submission.Id} {SubmissionFeed.MaxAttempts} times, skipping it: {ex}");
                    continue;
                }

                logger.Log(LogSeverity.Warning, "Saphira", $"Failed to post submission #{submission.Id}, retrying on the next run: {ex.Message}");
                return;
            }
        }
    }

    public TimeSpan GetStartDelay() => Interval;

    public TimeSpan GetInterval() => Interval;
}
