using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Billiards.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<UpsertTournamentRequestValidator>();
        services.AddScoped<AuditRecorder>();
        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<ClubService>();
        services.AddScoped<RankConfigService>();
        services.AddScoped<PlayerService>();
        services.AddScoped<TournamentService>();
        services.AddScoped<RegistrationService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<MatchService>();
        services.AddScoped<PublicSiteService>();
        return services;
    }
}
