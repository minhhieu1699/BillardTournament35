using System.Text.Json;
using Billiards.Domain;
using FluentValidation;

namespace Billiards.Application;

public static class ServiceSupport
{
    public static async Task EnsureAsync<T>(this IValidator<T> validator, T model, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(model, ct);
        if (!result.IsValid)
            throw new AppException(400, string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct()));
    }

    public static (int Page, int Size) NormalizePage(int page, int pageSize)
    {
        var p = page < 1 ? 1 : page;
        var s = pageSize < 1 ? 20 : Math.Min(pageSize, 100);
        return (p, s);
    }

    public static void EnsureVersion(long current, long? expected)
    {
        if (expected is null || current != expected)
            throw new AppException(409, "Dữ liệu đã được cập nhật ở thiết bị khác. Hãy tải lại.");
    }

    public static string SerializeCriteria(string[]? criteria)
    {
        var values = criteria is { Length: > 0 } ? criteria : RankingCriteriaCatalog.DefaultOrder;
        return JsonSerializer.Serialize(values);
    }

    public static string[] DeserializeCriteria(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return RankingCriteriaCatalog.DefaultOrder;
        return JsonSerializer.Deserialize<string[]>(json) ?? RankingCriteriaCatalog.DefaultOrder;
    }

    public static string Email(string email) => email.Trim().ToLowerInvariant();
}

public static class TournamentMapper
{
    public static RulesInput ToRules(TournamentRules rules) => new(
        rules.WinCondition,
        rules.TargetValue,
        rules.AllowDraw,
        rules.QualifiersPerGroup,
        rules.WinPoints,
        rules.DrawPoints,
        rules.LossPoints,
        rules.ForfeitOutcome,
        rules.NoShowOutcome,
        ServiceSupport.DeserializeCriteria(rules.RankingCriteria));

    public static void ApplyRules(TournamentRules rules, RulesInput input)
    {
        rules.WinCondition = input.WinCondition;
        rules.TargetValue = input.TargetValue;
        rules.AllowDraw = input.AllowDraw;
        rules.QualifiersPerGroup = input.QualifiersPerGroup;
        rules.WinPoints = input.WinPoints;
        rules.DrawPoints = input.DrawPoints;
        rules.LossPoints = input.LossPoints;
        rules.ForfeitOutcome = input.ForfeitOutcome;
        rules.NoShowOutcome = input.NoShowOutcome;
        rules.RankingCriteria = ServiceSupport.SerializeCriteria(input.RankingCriteria);
    }
}
