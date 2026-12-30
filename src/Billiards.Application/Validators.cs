using Billiards.Domain;
using FluentValidation;

namespace Billiards.Application;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(200);
    }
}

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(200);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Roles).NotEmpty().WithMessage("Chọn ít nhất một vai trò.");
        RuleForEach(x => x.Roles).Must(code => RoleCodes.All.Contains(code)).WithMessage("Vai trò không hợp lệ.");
    }
}

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Roles).NotEmpty().WithMessage("Chọn ít nhất một vai trò.");
        RuleForEach(x => x.Roles).Must(code => RoleCodes.All.Contains(code)).WithMessage("Vai trò không hợp lệ.");
    }
}

public class UpsertClubRequestValidator : AbstractValidator<UpsertClubRequest>
{
    public UpsertClubRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.City).MaximumLength(120);
    }
}

public class UpsertRankLevelRequestValidator : AbstractValidator<UpsertRankLevelRequest>
{
    public UpsertRankLevelRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32).Matches("^[A-Za-z0-9_-]+$")
            .WithMessage("Mã cấp độ chỉ gồm chữ, số, gạch ngang.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SeedRating).InclusiveBetween(0, 9999);
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 999);
    }
}

public class UpsertScoreRankRequestValidator : AbstractValidator<UpsertScoreRankRequest>
{
    public UpsertScoreRankRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(8).Matches("^[A-Za-z0-9]+$")
            .WithMessage("Mã hạng chỉ gồm chữ và số.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.MinRating).InclusiveBetween(0, 9999);
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 999);
    }
}

public class UpsertRankScoreRuleRequestValidator : AbstractValidator<UpsertRankScoreRuleRequest>
{
    public UpsertRankScoreRuleRequestValidator()
    {
        RuleFor(x => x.Relation).Must(RankScoreRelations.IsAllowed)
            .WithMessage("Quan hệ hạng không hợp lệ.");
        RuleFor(x => x.RankGap).InclusiveBetween(0, 20);
        RuleFor(x => x.RankGap).Equal(0).When(x => x.Relation == RankScoreRelations.Same)
            .WithMessage("Cùng hạng thì số hạng lệch phải bằng 0.");
        RuleFor(x => x.RankGap).GreaterThanOrEqualTo(1).When(x => x.Relation != RankScoreRelations.Same)
            .WithMessage("Khác hạng thì số hạng lệch phải từ 1 trở lên.");
        RuleFor(x => x.WinnerPoints).InclusiveBetween(-999, 999);
        RuleFor(x => x.LoserPoints).InclusiveBetween(-999, 999);
    }
}

public class UpsertPlayerRequestValidator : AbstractValidator<UpsertPlayerRequest>
{
    public UpsertPlayerRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().Must(p => PhoneNormalizer.Normalize(p).Length >= 9)
            .WithMessage("Số điện thoại chưa hợp lệ.");
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.AvatarUrl).MaximumLength(500);
        RuleFor(x => x.RankLevel).NotEmpty().MaximumLength(32).WithMessage("Cấp độ không hợp lệ.");
        RuleForEach(x => x.Titles).ChildRules(title =>
        {
            title.RuleFor(t => t.Title).NotEmpty().MaximumLength(200);
            title.RuleFor(t => t.Year).InclusiveBetween(1950, 2100).When(t => t.Year.HasValue);
        });
    }
}

public class UpsertTournamentRequestValidator : AbstractValidator<UpsertTournamentRequest>
{
    public UpsertTournamentRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Organizer).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Venue).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BannerUrl).MaximumLength(500);
        RuleFor(x => x.LawText).MaximumLength(4000);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("Ngày kết thúc phải sau hoặc bằng ngày khai mạc.");
        RuleFor(x => x.RegistrationDeadline).LessThanOrEqualTo(x => x.StartDate)
            .WithMessage("Hạn đăng ký phải trước hoặc bằng ngày khai mạc.");
        RuleFor(x => x.MaxPlayers).InclusiveBetween(2, 512).WithMessage("Số cơ thủ tối đa phải từ 2 đến 512.");
        RuleFor(x => x.EntryFee).GreaterThanOrEqualTo(0).When(x => x.EntryFee.HasValue);
        RuleFor(x => x.Rules).NotNull();
        RuleFor(x => x.Rules.TargetValue).InclusiveBetween(1, 999);
        RuleFor(x => x.Rules.QualifiersPerGroup).InclusiveBetween(1, 64);
        RuleFor(x => x.Rules.WinPoints).InclusiveBetween(0, 100);
        RuleFor(x => x.Rules.DrawPoints).InclusiveBetween(0, 100);
        RuleFor(x => x.Rules.LossPoints).InclusiveBetween(0, 100);
        RuleFor(x => x).Must(x => x.Format is not (TournamentFormat.GroupKnockout or TournamentFormat.RoundRobin)
                || x.Rules.QualifiersPerGroup < x.MaxPlayers)
            .WithMessage("Số người đi tiếp phải nhỏ hơn số cơ thủ tối đa.");
        RuleFor(x => x.Rules.RankingCriteria)
            .Must(list => list is null || (list.Length > 0 && list.Distinct().Count() == list.Length && list.All(RankingCriteriaCatalog.IsAllowed)))
            .WithMessage("Tiêu chí xếp hạng không hợp lệ hoặc bị trùng.");
    }
}

public class DuplicateTournamentRequestValidator : AbstractValidator<DuplicateTournamentRequest>
{
    public DuplicateTournamentRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public class CreateRegistrationRequestValidator : AbstractValidator<CreateRegistrationRequest>
{
    public CreateRegistrationRequestValidator()
    {
        RuleFor(x => x.PlayerId).NotEmpty();
    }
}

public class PublicRegisterRequestValidator : AbstractValidator<PublicRegisterRequest>
{
    public PublicRegisterRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().Must(p => PhoneNormalizer.Normalize(p).Length >= 9)
            .WithMessage("Số điện thoại chưa hợp lệ.");
        RuleFor(x => x.ClubName).MaximumLength(200);
        RuleFor(x => x.Address).MaximumLength(300);
    }
}

public class BulkIdsRequestValidator : AbstractValidator<BulkIdsRequest>
{
    public BulkIdsRequestValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().WithMessage("Chọn ít nhất một đăng ký.");
    }
}
