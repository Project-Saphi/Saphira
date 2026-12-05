namespace Saphira.Saphi.Core.Entity.Leaderboard;

/// <summary>
/// A ranked time or score. What <see cref="Time"/> measures depends on the game mode: centiseconds for most modes, points for the ring rally.
/// </summary>
public interface IScore
{
    int GameModeId { get; }
    int Time { get; }
    string TimeFormatted { get; }
}
