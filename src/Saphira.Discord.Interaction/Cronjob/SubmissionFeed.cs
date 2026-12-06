using Saphira.Saphi.Core;
using Saphira.Saphi.Core.Entity.Leaderboard;

namespace Saphira.Discord.Interaction.Cronjob;

/// <summary>
/// Decides which submissions the feed still has to post. Nothing is stored across restarts: on the first run the feed
/// posts what arrived within one interval and takes the newest older submission as already posted; from then on the
/// highest posted id decides.
/// </summary>
public class SubmissionFeed(TimeSpan interval, TimeProvider time)
{
    /// <summary>
    /// How often a submission may fail to post before it is skipped. The feed posts in order, so a submission that
    /// keeps failing holds back every newer one, and those could age out of the look-back window meanwhile.
    /// </summary>
    public const int MaxAttempts = 2;

    private readonly Lock _lock = new();
    private readonly Dictionary<int, int> _failures = [];
    private int? _lastPostedId;

    /// <summary>The highest id posted so far, or null before the first run.</summary>
    public int? LastPostedId
    {
        get { lock (_lock) { return _lastPostedId; } }
    }

    /// <summary>The submissions to post, oldest first. The first call also sets where the feed starts.</summary>
    public List<Submission> SelectUnposted(IReadOnlyList<Submission> recent)
    {
        lock (_lock)
        {
            var cutoff = time.GetUtcNow() - interval;
            var lastPostedId = _lastPostedId;

            List<Submission> unposted = [.. recent
                .Where(s => lastPostedId.HasValue
                    ? s.Id > lastPostedId.Value
                    : SaphiTimestamp.Parse(s.SubmittedAt) >= cutoff)
                .OrderBy(s => s.Id)];

            _lastPostedId ??= recent
                .Where(s => !unposted.Contains(s))
                .Select(s => s.Id)
                .DefaultIfEmpty(0)
                .Max();

            return unposted;
        }
    }

    /// <summary>
    /// Call only once a submission is really posted: a failed post is not marked, so the next run tries it again.
    /// </summary>
    public void MarkPosted(Submission submission)
    {
        lock (_lock)
        {
            _lastPostedId = Math.Max(_lastPostedId ?? 0, submission.Id);
            _failures.Remove(submission.Id);
        }
    }

    /// <summary>
    /// Records that a submission failed to post. Returns true once it has failed <see cref="MaxAttempts"/> times: it then
    /// counts as done, so the feed moves on to newer submissions. Otherwise it is tried again on the next run.
    /// </summary>
    public bool MarkFailed(Submission submission)
    {
        lock (_lock)
        {
            var failures = _failures.GetValueOrDefault(submission.Id) + 1;

            if (failures < MaxAttempts)
            {
                _failures[submission.Id] = failures;
                return false;
            }

            _failures.Remove(submission.Id);
            _lastPostedId = Math.Max(_lastPostedId ?? 0, submission.Id);
            return true;
        }
    }
}
