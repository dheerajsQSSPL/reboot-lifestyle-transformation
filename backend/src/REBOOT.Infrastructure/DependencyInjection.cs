using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using REBOOT.Application.Authentication;
using REBOOT.Application.Assessments;
using REBOOT.Application.Challenges;
using REBOOT.Application.Tracking;
using REBOOT.Application.Analytics;
using REBOOT.Application.Coach;
using REBOOT.Domain.Users;
using REBOOT.Infrastructure.Persistence;
using REBOOT.Infrastructure.Authentication;
using REBOOT.Infrastructure.Coach;

namespace REBOOT.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Reboot");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:Reboot using local user-secrets or a secure environment setting.");
        }

        services.AddDbContext<RebootDbContext>(options => options.UseSqlServer(connectionString));
        var jwt = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
            ?? throw new InvalidOperationException("Configure Jwt:Issuer, Jwt:Audience, and Jwt:SigningKey using a secure environment-specific setting.");
        if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience) ||
            string.IsNullOrWhiteSpace(jwt.SigningKey) || Encoding.UTF8.GetByteCount(jwt.SigningKey) < 32 ||
            jwt.LifetimeMinutes is < 5 or > 60)
        {
            throw new InvalidOperationException("JWT configuration is invalid. Configure an issuer, audience, a signing key of at least 32 bytes, and a lifetime from 5 to 60 minutes.");
        }

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ILifestyleAssessmentRepository, LifestyleAssessmentRepository>();
        services.AddScoped<IChallengeRepository, ChallengeRepository>();
        services.AddScoped<IDailyTrackingRepository, DailyTrackingRepository>();
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<ICoachConsentRepository, CoachConsentRepository>();
        services.Configure<LlmSettings>(configuration.GetSection(LlmSettings.SectionName));
        services.AddHttpClient<OpenAiResponsesProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(25);
            client.MaxResponseContentBufferSize = 65_536;
        });
        services.AddScoped<ICoachProvider>(provider => provider.GetRequiredService<OpenAiResponsesProvider>());
        services.AddScoped<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Cookies.TryGetValue("reboot_auth", out var token))
                        {
                            context.Token = token;
                        }
                        return Task.CompletedTask;
                    }
                };
            });
        services.AddAuthorization();
        return services;
    }
}
