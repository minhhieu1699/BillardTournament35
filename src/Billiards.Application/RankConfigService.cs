using Billiards.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class RankConfigService
{
    private readonly IAppDbContext _db;
    private readonly AuditRecorder _audit;
    private readonly IValidator<UpsertRankLevelRequest> _levelValidator;
    private readonly IValidator<UpsertScoreRankRequest> _rankValidator;
    private readonly IValidator<UpsertRankScoreRuleRequest> _ruleValidator;

    public RankConfigService(
        IAppDbContext db,
        AuditRecorder audit,
        IValidator<UpsertRankLevelRequest> levelValidator,
        IValidator<UpsertScoreRankRequest> rankValidator,
        IValidator<UpsertRankScoreRuleRequest> ruleValidator)
    {
        _db = db;
        _audit = audit;
        _levelValidator = levelValidator;
        _rankValidator = rankValidator;
        _ruleValidator = ruleValidator;
    }

    public async Task<IReadOnlyList<RankLevelDto>> ListLevelsAsync(CancellationToken ct)
    {
        var levels = await _db.RankLevels.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync(ct);
        var counts = await _db.Players.GroupBy(p => p.RankLevel)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var map = counts.ToDictionary(x => x.Code, x => x.Count);
        return levels.Select(x => new RankLevelDto(x.Id, x.Code, x.Name, x.SeedRating, x.SortOrder, map.GetValueOrDefault(x.Code))).ToList();
    }

    public async Task<IReadOnlyList<ScoreRankDto>> ListRanksAsync(CancellationToken ct)
    {
        var ranks = await _db.ScoreRanks.OrderByDescending(x => x.SortOrder).ToListAsync(ct);
        var counts = await _db.Players.GroupBy(p => p.ScoreRank)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var map = counts.ToDictionary(x => x.Code, x => x.Count);
        return ranks.Select(x => new ScoreRankDto(x.Id, x.Code, x.Name, x.MinRating, x.SortOrder, map.GetValueOrDefault(x.Code))).ToList();
    }

    public async Task<RankLevelDto> CreateLevelAsync(UpsertRankLevelRequest request, CancellationToken ct)
    {
        await _levelValidator.EnsureAsync(request, ct);
        var code = request.Code.Trim();
        if (await _db.RankLevels.AnyAsync(x => x.Code == code, ct))
            throw new AppException(409, "Mã cấp độ đã tồn tại.");
        var entity = new RankLevelConfig
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = request.Name.Trim(),
            SeedRating = request.SeedRating,
            SortOrder = request.SortOrder
        };
        _db.RankLevels.Add(entity);
        _audit.Add("rank-level.create", "RankLevel", entity.Id, null, $"Thêm cấp độ {entity.Name}.");
        await _db.SaveChangesAsync(ct);
        return (await ListLevelsAsync(ct)).Single(x => x.Id == entity.Id);
    }

    public async Task<RankLevelDto> UpdateLevelAsync(Guid id, UpsertRankLevelRequest request, CancellationToken ct)
    {
        await _levelValidator.EnsureAsync(request, ct);
        var entity = await _db.RankLevels.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy cấp độ.");
        var code = request.Code.Trim();
        if (!string.Equals(entity.Code, code, StringComparison.Ordinal) && await _db.Players.AnyAsync(p => p.RankLevel == entity.Code, ct))
            throw new AppException(409, "Cấp độ đang được dùng, không đổi mã.");
        if (await _db.RankLevels.AnyAsync(x => x.Id != id && x.Code == code, ct))
            throw new AppException(409, "Mã cấp độ đã tồn tại.");

        var seedChanged = entity.SeedRating != request.SeedRating;
        var oldCode = entity.Code;
        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.SeedRating = request.SeedRating;
        entity.SortOrder = request.SortOrder;
        if (seedChanged)
            await ReseedUnplayedAsync(oldCode, request.SeedRating, ct);
        _audit.Add("rank-level.update", "RankLevel", entity.Id, null, $"Cập nhật cấp độ {entity.Name}.");
        await _db.SaveChangesAsync(ct);
        return (await ListLevelsAsync(ct)).Single(x => x.Id == entity.Id);
    }

    public async Task DeleteLevelAsync(Guid id, CancellationToken ct)
    {
        var entity = await _db.RankLevels.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy cấp độ.");
        if (await _db.Players.AnyAsync(p => p.RankLevel == entity.Code, ct))
            throw new AppException(409, "Cấp độ đang được dùng, không thể xóa.");
        if (await _db.RankLevels.CountAsync(ct) <= 1)
            throw new AppException(400, "Cần giữ ít nhất một cấp độ.");
        _db.RankLevels.Remove(entity);
        _audit.Add("rank-level.delete", "RankLevel", entity.Id, null, $"Xóa cấp độ {entity.Name}.");
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ScoreRankDto> CreateRankAsync(UpsertScoreRankRequest request, CancellationToken ct)
    {
        await _rankValidator.EnsureAsync(request, ct);
        await EnsureRankUniqueAsync(null, request, ct);
        var entity = new ScoreRankConfig
        {
            Id = Guid.NewGuid(),
            Code = request.Code.Trim().ToUpperInvariant(),
            Name = request.Name.Trim(),
            MinRating = request.MinRating,
            SortOrder = request.SortOrder
        };
        _db.ScoreRanks.Add(entity);
        _audit.Add("score-rank.create", "ScoreRank", entity.Id, null, $"Thêm hạng {entity.Code}.");
        await _db.SaveChangesAsync(ct);
        await RecalcScoreRanksAsync(ct);
        return (await ListRanksAsync(ct)).Single(x => x.Id == entity.Id);
    }

    public async Task<ScoreRankDto> UpdateRankAsync(Guid id, UpsertScoreRankRequest request, CancellationToken ct)
    {
        await _rankValidator.EnsureAsync(request, ct);
        var entity = await _db.ScoreRanks.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy hạng.");
        await EnsureRankUniqueAsync(id, request, ct);
        var code = request.Code.Trim().ToUpperInvariant();
        if (!string.Equals(entity.Code, code, StringComparison.Ordinal) && await _db.Players.AnyAsync(p => p.ScoreRank == entity.Code, ct))
            throw new AppException(409, "Hạng đang được dùng, không đổi mã.");
        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.MinRating = request.MinRating;
        entity.SortOrder = request.SortOrder;
        _audit.Add("score-rank.update", "ScoreRank", entity.Id, null, $"Cập nhật hạng {entity.Code}.");
        await _db.SaveChangesAsync(ct);
        await RecalcScoreRanksAsync(ct);
        return (await ListRanksAsync(ct)).Single(x => x.Id == entity.Id);
    }

    public async Task DeleteRankAsync(Guid id, CancellationToken ct)
    {
        var entity = await _db.ScoreRanks.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy hạng.");
        if (await _db.ScoreRanks.CountAsync(ct) <= 1)
            throw new AppException(400, "Cần giữ ít nhất một hạng.");
        _db.ScoreRanks.Remove(entity);
        _audit.Add("score-rank.delete", "ScoreRank", entity.Id, null, $"Xóa hạng {entity.Code}.");
        await _db.SaveChangesAsync(ct);
        await RecalcScoreRanksAsync(ct);
    }

    public async Task<IReadOnlyList<RankScoreRuleDto>> ListScoreRulesAsync(CancellationToken ct)
    {
        var rules = await _db.RankScoreRules.AsNoTracking().ToListAsync(ct);
        return rules
            .OrderBy(x => RelationOrder(x.Relation))
            .ThenBy(x => x.RankGap)
            .Select(x => new RankScoreRuleDto(x.Id, x.Relation, x.RankGap, x.WinnerPoints, x.LoserPoints))
            .ToList();
    }

    public async Task<RankScoreRuleDto> CreateScoreRuleAsync(UpsertRankScoreRuleRequest request, CancellationToken ct)
    {
        await _ruleValidator.EnsureAsync(request, ct);
        await EnsureScoreRuleUniqueAsync(null, request, ct);
        var entity = new RankScoreRule
        {
            Id = Guid.NewGuid(),
            Relation = request.Relation,
            RankGap = request.RankGap,
            WinnerPoints = request.WinnerPoints,
            LoserPoints = request.LoserPoints
        };
        _db.RankScoreRules.Add(entity);
        _audit.Add("rank-score.create", "RankScoreRule", entity.Id, null, "Thêm mức tính điểm theo hạng.");
        await _db.SaveChangesAsync(ct);
        return (await ListScoreRulesAsync(ct)).Single(x => x.Id == entity.Id);
    }

    public async Task<RankScoreRuleDto> UpdateScoreRuleAsync(Guid id, UpsertRankScoreRuleRequest request, CancellationToken ct)
    {
        await _ruleValidator.EnsureAsync(request, ct);
        var entity = await _db.RankScoreRules.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy mức tính điểm.");
        await EnsureScoreRuleUniqueAsync(id, request, ct);
        entity.Relation = request.Relation;
        entity.RankGap = request.RankGap;
        entity.WinnerPoints = request.WinnerPoints;
        entity.LoserPoints = request.LoserPoints;
        _audit.Add("rank-score.update", "RankScoreRule", entity.Id, null, "Cập nhật mức tính điểm theo hạng.");
        await _db.SaveChangesAsync(ct);
        return (await ListScoreRulesAsync(ct)).Single(x => x.Id == entity.Id);
    }

    public async Task DeleteScoreRuleAsync(Guid id, CancellationToken ct)
    {
        var entity = await _db.RankScoreRules.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy mức tính điểm.");
        _db.RankScoreRules.Remove(entity);
        _audit.Add("rank-score.delete", "RankScoreRule", entity.Id, null, "Xóa mức tính điểm theo hạng.");
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<RankScoreRuleBand>> ScoreRulesAsync(CancellationToken ct)
    {
        var rules = await _db.RankScoreRules.AsNoTracking().ToListAsync(ct);
        return rules.Select(x => new RankScoreRuleBand(x.Relation, x.RankGap, x.WinnerPoints, x.LoserPoints)).ToList();
    }

    public async Task EnsureLevelAsync(string code, CancellationToken ct)
    {
        if (!await _db.RankLevels.AnyAsync(x => x.Code == code, ct))
            throw new AppException(400, "Cấp độ không hợp lệ.");
    }

    public async Task<string> DefaultLevelCodeAsync(CancellationToken ct)
    {
        var beginner = await _db.RankLevels.FirstOrDefaultAsync(x => x.Code == RankLevels.Beginner, ct);
        if (beginner is not null)
            return beginner.Code;
        var first = await _db.RankLevels.OrderBy(x => x.SortOrder).FirstOrDefaultAsync(ct)
            ?? throw new AppException(400, "Chưa cấu hình cấp độ.");
        return first.Code;
    }

    public async Task<decimal> SeedAsync(string code, CancellationToken ct)
    {
        var level = await _db.RankLevels.FirstOrDefaultAsync(x => x.Code == code, ct)
            ?? throw new AppException(400, "Cấp độ không hợp lệ.");
        return level.SeedRating;
    }

    public async Task<IReadOnlyList<ScoreRankBand>> BandsAsync(CancellationToken ct)
    {
        var ranks = await _db.ScoreRanks.AsNoTracking().ToListAsync(ct);
        if (ranks.Count == 0)
            return RatingPolicy.DefaultBands;
        return ranks.Select(x => new ScoreRankBand(x.Code, x.MinRating, x.SortOrder)).ToList();
    }

    public async Task<string> RankOfAsync(decimal rating, CancellationToken ct) =>
        RatingPolicy.RankOf(rating, await BandsAsync(ct));

    public async Task RecalcScoreRanksAsync(CancellationToken ct)
    {
        var bands = await BandsAsync(ct);
        foreach (var player in await _db.Players.ToListAsync(ct))
            player.ScoreRank = RatingPolicy.RankOf(player.Rating, bands);
        await _db.SaveChangesAsync(ct);
    }

    private async Task ReseedUnplayedAsync(string levelCode, decimal seed, CancellationToken ct)
    {
        var bands = await BandsAsync(ct);
        var played = await _db.RatingChanges.Select(c => c.PlayerId).Distinct().ToListAsync(ct);
        var players = await _db.Players.Where(p => p.RankLevel == levelCode && !played.Contains(p.Id)).ToListAsync(ct);
        foreach (var player in players)
        {
            player.RatingSeed = seed;
            player.Rating = seed;
            player.ScoreRank = RatingPolicy.RankOf(seed, bands);
        }
    }

    private async Task EnsureScoreRuleUniqueAsync(Guid? id, UpsertRankScoreRuleRequest request, CancellationToken ct)
    {
        if (await _db.RankScoreRules.AnyAsync(x => x.Id != id && x.Relation == request.Relation && x.RankGap == request.RankGap, ct))
            throw new AppException(409, "Mức tính điểm cho quan hệ hạng này đã tồn tại.");
    }

    private static int RelationOrder(string relation) => relation switch
    {
        RankScoreRelations.Same => 0,
        RankScoreRelations.WinnerHigher => 1,
        RankScoreRelations.WinnerLower => 2,
        _ => 9
    };

    private async Task EnsureRankUniqueAsync(Guid? id, UpsertScoreRankRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.ScoreRanks.AnyAsync(x => x.Id != id && x.Code == code, ct))
            throw new AppException(409, "Mã hạng đã tồn tại.");
        if (await _db.ScoreRanks.AnyAsync(x => x.Id != id && x.MinRating == request.MinRating, ct))
            throw new AppException(409, "Mốc điểm hạng đã tồn tại.");
        if (await _db.ScoreRanks.AnyAsync(x => x.Id != id && x.SortOrder == request.SortOrder, ct))
            throw new AppException(409, "Thứ tự hạng đã tồn tại.");
    }
}
