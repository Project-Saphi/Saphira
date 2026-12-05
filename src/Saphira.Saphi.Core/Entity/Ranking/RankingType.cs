namespace Saphira.Saphi.Core.Entity.Ranking;

public enum RankingType
{
    Points,
    AverageFinish,
    AverageRank,
    TotalTime,
    SrPr,
    MedalTable,
    Percentile
}

public static class RankingTypeExtensions
{
    public static string ToPath(this RankingType type) => type switch
    {
        RankingType.Points => "points",
        RankingType.AverageFinish => "average-finish",
        RankingType.AverageRank => "average-rank",
        RankingType.TotalTime => "total-time",
        RankingType.SrPr => "sr-pr",
        RankingType.MedalTable => "medal-table",
        RankingType.Percentile => "percentile",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static string ToDisplayName(this RankingType type) => type switch
    {
        RankingType.Points => "Points",
        RankingType.AverageFinish => "Average Finish",
        RankingType.AverageRank => "Average Rank",
        RankingType.TotalTime => "Total Time",
        RankingType.SrPr => "SR:PR",
        RankingType.MedalTable => "Medal Table",
        RankingType.Percentile => "Percentile",
        _ => type.ToString()
    };
}
