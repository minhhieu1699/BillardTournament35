using Billiards.Domain;

namespace Billiards.Domain.Tests;

public class PolicyTests
{
    [Theory]
    [InlineData(TournamentStatus.Draft, TournamentStatus.RegistrationOpen, true)]
    [InlineData(TournamentStatus.RegistrationOpen, TournamentStatus.RegistrationClosed, true)]
    [InlineData(TournamentStatus.RegistrationClosed, TournamentStatus.InProgress, true)]
    [InlineData(TournamentStatus.InProgress, TournamentStatus.Completed, true)]
    [InlineData(TournamentStatus.Completed, TournamentStatus.Draft, false)]
    [InlineData(TournamentStatus.Draft, TournamentStatus.InProgress, false)]
    [InlineData(TournamentStatus.Cancelled, TournamentStatus.Draft, false)]
    public void Status_transitions_follow_the_lifecycle(TournamentStatus from, TournamentStatus to, bool allowed)
    {
        Assert.Equal(allowed, TournamentStatusPolicy.CanTransition(from, to));
    }

    [Fact]
    public void Full_field_sends_the_next_player_to_the_waitlist()
    {
        Assert.Equal(AdmissionKind.Pending, RegistrationPolicy.Admit(7, 8));
        Assert.Equal(AdmissionKind.Waitlisted, RegistrationPolicy.Admit(8, 8));
    }

    [Fact]
    public void Confirm_is_blocked_when_every_slot_is_taken()
    {
        Assert.False(RegistrationPolicy.CanConfirm(RegistrationStatus.Waitlisted, 8, 8));
        Assert.True(RegistrationPolicy.CanConfirm(RegistrationStatus.Waitlisted, 7, 8));
        Assert.False(RegistrationPolicy.CanConfirm(RegistrationStatus.Confirmed, 7, 8));
    }

    [Theory]
    [InlineData("+84 90 123 4567", "0901234567")]
    [InlineData("090-123-4567", "0901234567")]
    [InlineData("0901234567", "0901234567")]
    public void Phone_numbers_normalize_to_local_digits(string raw, string expected)
    {
        Assert.Equal(expected, PhoneNormalizer.Normalize(raw));
    }

    [Fact]
    public void Rating_seed_and_letter_rank_follow_the_temporary_bands()
    {
        Assert.Equal(600m, RatingPolicy.SeedFromRankLevel(RankLevels.Beginner));
        Assert.Equal(1400m, RatingPolicy.SeedFromRankLevel(RankLevels.Advanced));
        Assert.Equal(ScoreRanks.H, RatingPolicy.RankOf(600m));
        Assert.Equal(ScoreRanks.D, RatingPolicy.RankOf(1400m));
        Assert.Equal(ScoreRanks.A, RatingPolicy.RankOf(2000m));
        Assert.Equal(0, RatingPolicy.SuggestedFrameHandicap(ScoreRanks.D, ScoreRanks.D));
        Assert.Equal(2, RatingPolicy.SuggestedFrameHandicap(ScoreRanks.D, ScoreRanks.E));
        Assert.Equal(3, RatingPolicy.SuggestedFrameHandicap(ScoreRanks.D, ScoreRanks.F));
        var custom = new[] { new ScoreRankBand("Z", 0m, 0), new ScoreRankBand("Y", 650m, 1) };
        Assert.Equal("Z", RatingPolicy.RankOf(621.8m, custom));
        Assert.Equal("Y", RatingPolicy.RankOf(650m, custom));
    }

    [Fact]
    public void Rank_score_rules_use_the_configured_gap()
    {
        var same = RatingPolicy.ScoreByRank(ScoreRanks.D, ScoreRanks.D, RatingPolicy.DefaultScoreRules);
        var higher = RatingPolicy.ScoreByRank(ScoreRanks.C, ScoreRanks.D, RatingPolicy.DefaultScoreRules);
        var upset = RatingPolicy.ScoreByRank(ScoreRanks.E, ScoreRanks.C, RatingPolicy.DefaultScoreRules);
        Assert.Equal((8m, -8m), same);
        Assert.Equal((6m, -6m), higher);
        Assert.Equal((16m, -16m), upset);
    }

    [Fact]
    public void Beating_a_stronger_player_moves_more_rating_than_beating_a_weaker_one()
    {
        var upset = RatingPolicy.WinnerDelta(1000m, 1400m, 7, 3);
        var expected = RatingPolicy.WinnerDelta(1400m, 1000m, 7, 3);
        Assert.True(upset > expected);
        Assert.InRange(upset, 3m, 30m);
        Assert.InRange(expected, 3m, 30m);
    }

    [Fact]
    public void Race_to_requires_the_winner_to_reach_the_target_exactly()
    {
        RatingPolicy.EnsureScore(WinCondition.RaceTo, 7, false, 7, 4);
        Assert.Throws<InvalidOperationException>(() => RatingPolicy.EnsureScore(WinCondition.RaceTo, 7, false, 6, 4));
        Assert.Throws<InvalidOperationException>(() => RatingPolicy.EnsureScore(WinCondition.RaceTo, 7, false, 7, 7));
    }
}
