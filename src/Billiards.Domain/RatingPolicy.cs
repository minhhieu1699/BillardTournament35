namespace Billiards.Domain;

/// <summary>
/// Công thức tạm thời, chọn theo cách tính phổ biến của giải phong trào:
/// thắng người mạnh hơn thì được nhiều điểm hơn, tỷ số đậm thì đổi điểm nhiều hơn.
/// Có thể thay sau khi ban tổ chức chốt luật.
/// </summary>
public static class RatingPolicy
{
    public static decimal SeedFromRankLevel(string rankLevel) => rankLevel switch
    {
        RankLevels.Beginner => 600m,
        RankLevels.Intermediate => 1000m,
        RankLevels.Advanced => 1400m,
        RankLevels.Master => 1800m,
        RankLevels.Professional => 2000m,
        _ => 1000m
    };

    public static readonly ScoreRankBand[] DefaultBands =
    [
        new(ScoreRanks.H, 0m, 0),
        new(ScoreRanks.G, 700m, 1),
        new(ScoreRanks.F, 900m, 2),
        new(ScoreRanks.E, 1100m, 3),
        new(ScoreRanks.D, 1300m, 4),
        new(ScoreRanks.C, 1500m, 5),
        new(ScoreRanks.B, 1700m, 6),
        new(ScoreRanks.A, 1900m, 7)
    ];

    public static string RankOf(decimal rating, IReadOnlyList<ScoreRankBand>? bands = null)
    {
        var list = (bands is { Count: > 0 } ? bands : DefaultBands)
            .OrderByDescending(b => b.MinRating)
            .ThenByDescending(b => b.SortOrder)
            .ToList();
        foreach (var band in list)
        {
            if (rating >= band.MinRating)
                return band.Code;
        }
        return list[^1].Code;
    }

    public static int RankIndex(string rank, IReadOnlyList<ScoreRankBand>? bands = null)
    {
        var list = bands is { Count: > 0 } ? bands : DefaultBands;
        var match = list.FirstOrDefault(b => b.Code == rank);
        return match?.SortOrder ?? 0;
    }

    public static int SuggestedFrameHandicap(string rankA, string rankB, IReadOnlyList<ScoreRankBand>? bands = null)
    {
        var gap = Math.Abs(RankIndex(rankA, bands) - RankIndex(rankB, bands));
        if (gap <= 0) return 0;
        if (gap == 1) return 2;
        return 3;
    }

    public static readonly RankScoreRuleBand[] DefaultScoreRules =
    [
        new(RankScoreRelations.Same, 0, 8m, -8m),
        new(RankScoreRelations.WinnerHigher, 1, 6m, -6m),
        new(RankScoreRelations.WinnerHigher, 2, 4m, -4m),
        new(RankScoreRelations.WinnerLower, 1, 12m, -12m),
        new(RankScoreRelations.WinnerLower, 2, 16m, -16m)
    ];

    public static (decimal WinnerPoints, decimal LoserPoints)? ScoreByRank(
        string winnerRank,
        string loserRank,
        IReadOnlyList<RankScoreRuleBand>? rules,
        IReadOnlyList<ScoreRankBand>? bands = null)
    {
        if (rules is not { Count: > 0 })
            return null;

        var gap = RankIndex(winnerRank, bands) - RankIndex(loserRank, bands);
        var relation = gap == 0
            ? RankScoreRelations.Same
            : gap > 0 ? RankScoreRelations.WinnerHigher : RankScoreRelations.WinnerLower;
        var abs = Math.Abs(gap);
        var match = rules
            .Where(rule => rule.Relation == relation && rule.RankGap <= abs)
            .OrderByDescending(rule => rule.RankGap)
            .FirstOrDefault();
        return match is null ? null : (match.WinnerPoints, match.LoserPoints);
    }

    public static string RelationOf(string rankA, string rankB, IReadOnlyList<ScoreRankBand>? bands = null)
    {
        var gap = RankIndex(rankA, bands) - RankIndex(rankB, bands);
        if (gap == 0) return RankScoreRelations.Same;
        return gap > 0 ? RankScoreRelations.WinnerHigher : RankScoreRelations.WinnerLower;
    }

    public static decimal WinnerDelta(decimal winnerRating, decimal loserRating, int winnerScore, int loserScore)
    {
        var margin = winnerScore - loserScore;
        var bas = loserScore <= 0 ? 12m : margin >= 3 ? 10m : margin == 2 ? 9m : 8m;
        var expected = Expected(winnerRating, loserRating);
        var swing = 2.2m - 2.4m * expected;
        var points = Math.Round(bas * swing, 1, MidpointRounding.AwayFromZero);
        if (points < 3m) points = 3m;
        if (points > 30m) points = 30m;
        return points;
    }

    public static decimal Expected(decimal rating, decimal opponentRating)
    {
        var exponent = (double)((opponentRating - rating) / 400m);
        return (decimal)(1d / (1d + Math.Pow(10d, exponent)));
    }

    public static void EnsureScore(WinCondition condition, int target, bool allowDraw, int scoreA, int scoreB)
    {
        if (scoreA < 0 || scoreB < 0)
            throw new InvalidOperationException("Tỷ số không được âm.");
        if (scoreA == scoreB)
        {
            if (!allowDraw)
                throw new InvalidOperationException("Giải này không cho phép hòa.");
            return;
        }

        var winner = Math.Max(scoreA, scoreB);
        var loser = Math.Min(scoreA, scoreB);
        switch (condition)
        {
            case WinCondition.RaceTo:
                if (winner != target || loser >= target)
                    throw new InvalidOperationException($"Race đến {target}: người thắng phải đúng {target}, người thua phải nhỏ hơn {target}.");
                break;
            case WinCondition.BestOf:
                var need = target / 2 + 1;
                if (target < 1 || target % 2 == 0 || winner != need || loser >= need)
                    throw new InvalidOperationException($"Best of {target}: người thắng phải đúng {need} ván.");
                break;
            case WinCondition.FirstToPoints:
                if (winner < target || loser >= winner)
                    throw new InvalidOperationException($"Đạt {target} điểm: người thắng phải có ít nhất {target} và cao hơn đối thủ.");
                break;
        }
    }
}
