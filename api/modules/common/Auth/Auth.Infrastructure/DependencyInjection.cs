using Auth.Application;
using Auth.Application.Options;
using Auth.Application.Services;
using Auth.Domain.Repositories;
using Auth.Infrastructure.Authentication;
using Auth.Infrastructure.Options;
using Auth.Infrastructure.Repositories;
using Auth.Infrastructure.Seeders;
using Auth.Infrastructure.Services;
using Messaging.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Seeders;

namespace Auth.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAuthInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddAuthApplication();

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<IUserPermissionRepository, UserPermissionRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IPermissionCache, NullPermissionCache>();

        services.AddScoped<IUsersByPermissionResolver, UsersByPermissionResolver>();
        services.AddScoped<IAccountsByGroupResolver, AccountsByGroupResolver>();
        services.AddScoped<IAccountEmailResolver, AccountEmailResolver>();

        services
            .AddOptions<AuthCookieOptions>()
            .Bind(configuration.GetSection(AuthCookieOptions.SectionName));

        services.AddOptions<AuthOptions>().Bind(configuration.GetSection(AuthOptions.SectionName));

        services
            .AddOptions<AdminSeedOptions>()
            .Bind(configuration.GetSection(AdminSeedOptions.SectionName));
        services
            .AddOptions<SellerSeedOptions>()
            .Bind(configuration.GetSection(SellerSeedOptions.SectionName));

        services.AddDataProtection();
        services.AddSingleton<
            IPasswordResetTokenService,
            DataProtectionPasswordResetTokenService
        >();
        services.AddScoped<IPasswordResetEmailSender, PasswordResetEmailSender>();
        services.AddScoped<IWelcomeEmailSender, WelcomeEmailSender>();
        services.AddScoped<IApiTokenService, ApiTokenService>();

        services.AddScoped<IStartupSeeder, AdminSeedSeeder>();
        services.AddScoped<IStartupSeeder, SellerSeedSeeder>();

        services
            .AddAuthentication(SessionAuthDefaults.Scheme)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
                SessionAuthDefaults.Scheme,
                _ => { }
            );

        return services;
    }
}
