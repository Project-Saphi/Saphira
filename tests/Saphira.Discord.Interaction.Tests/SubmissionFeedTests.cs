using Discord;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Discord.Interaction.Cronjob;
using Saphira.Discord.Messaging;
using Saphira.Saphi.Api;
using Saphira.Saphi.Api.Response;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Core.Entity.User;

namespace Saphira.Discord.Interaction.Tests;

public class SubmissionFeedTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private FakeTimeProvider _time = null!;
    private SubmissionFeed _feed = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        _feed = new SubmissionFeed(Interval, _time);
    }

    private Submission Submitted(int id, TimeSpan ago) =>
        new() { Id = id, SubmittedAt = (_time.GetUtcNow() - ago).ToString("yyyy-MM-dd HH:mm:ss") };

    private static List<int> Ids(IEnumerable<Submission> submissions) => [.. submissions.Select(s => s.Id)];

    [Test]
    public void TheFirstRunPostsOnlyWhatArrivedWithinOneInterval()
    {
        var unposted = _feed.SelectUnposted([Submitted(3, TimeSpan.FromSeconds(10)), Submitted(2, TimeSpan.FromSeconds(90)), Submitted(1, TimeSpan.FromSeconds(30))]);

        Assert.Multiple(() =>
        {
            Assert.That(Ids(unposted), Is.EqualTo(new[] { 1, 3 }), "oldest first");
            Assert.That(_feed.LastPostedId, Is.EqualTo(2), "the older submission counts as posted");
        });
    }

    [Test]
    public void AQuietFirstRunStartsFromTheNewestSubmission()
    {
        var unposted = _feed.SelectUnposted([Submitted(5, TimeSpan.FromSeconds(100))]);

        Assert.Multiple(() =>
        {
            Assert.That(unposted, Is.Empty);
            Assert.That(_feed.LastPostedId, Is.EqualTo(5));
        });
    }

    [Test]
    public void AnEmptyFirstRunStartsFromZero()
    {
        _feed.SelectUnposted([]);

        Assert.That(_feed.LastPostedId, Is.Zero);
    }

    [Test]
    public void LaterRunsPostEverythingNewerThanTheLastPost()
    {
        _feed.SelectUnposted([Submitted(5, TimeSpan.FromSeconds(100))]);
        _time.Advance(TimeSpan.FromMinutes(5));

        var unposted = _feed.SelectUnposted([Submitted(4, TimeSpan.FromMinutes(3)), Submitted(6, TimeSpan.FromMinutes(3)), Submitted(5, TimeSpan.Zero)]);

        Assert.That(Ids(unposted), Is.EqualTo(new[] { 6 }), "late but newer than the last post still counts");
    }

    [Test]
    public void ASubmissionIsOnlyDoneOnceItIsMarkedPosted()
    {
        var recent = new List<Submission> { Submitted(1, TimeSpan.FromSeconds(10)), Submitted(2, TimeSpan.FromSeconds(5)) };

        var first = _feed.SelectUnposted(recent);
        _feed.MarkPosted(first[0]);

        Assert.That(Ids(_feed.SelectUnposted(recent)), Is.EqualTo(new[] { 2 }), "the failed post is tried again");
    }

    [Test]
    public void MarkingNeverMovesBackwards()
    {
        _feed.MarkPosted(new Submission { Id = 9 });
        _feed.MarkPosted(new Submission { Id = 4 });

        Assert.That(_feed.LastPostedId, Is.EqualTo(9));
    }
}

public class SubmissionFeedFailureTests
{
    private SubmissionFeed _feed = null!;
    private FakeTimeProvider _time = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        _feed = new SubmissionFeed(TimeSpan.FromMinutes(1), _time);
    }

    private Submission Recent(int id) =>
        new() { Id = id, SubmittedAt = _time.GetUtcNow().AddSeconds(-10).ToString("yyyy-MM-dd HH:mm:ss") };

    [Test]
    public void AFailedSubmissionIsTriedAgainOnce()
    {
        var recent = new List<Submission> { Recent(1), Recent(2) };
        _feed.SelectUnposted(recent);

        Assert.Multiple(() =>
        {
            Assert.That(_feed.MarkFailed(recent[0]), Is.False);
            Assert.That(_feed.SelectUnposted(recent).Select(s => s.Id), Is.EqualTo(new[] { 1, 2 }));
        });
    }

    [Test]
    public void ASubmissionThatKeepsFailingIsSkippedSoNewerOnesFollow()
    {
        var recent = new List<Submission> { Recent(1), Recent(2) };
        _feed.SelectUnposted(recent);

        for (var attempt = 1; attempt < SubmissionFeed.MaxAttempts; attempt++)
        {
            Assert.That(_feed.MarkFailed(recent[0]), Is.False);
        }

        Assert.Multiple(() =>
        {
            Assert.That(_feed.MarkFailed(recent[0]), Is.True);
            Assert.That(_feed.SelectUnposted(recent).Select(s => s.Id), Is.EqualTo(new[] { 2 }));
        });
    }

    [Test]
    public void PostingResetsTheFailures()
    {
        var submission = Recent(1);
        _feed.SelectUnposted([submission]);

        _feed.MarkFailed(submission);
        _feed.MarkPosted(submission);

        Assert.That(_feed.LastPostedId, Is.EqualTo(1));
    }
}
