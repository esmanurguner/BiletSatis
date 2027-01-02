using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Infrastructure.Identity;
using SahneBilet.Infrastructure.Persistence;
using SahneBilet.Infrastructure.Persistence.Seed;
using SahneBilet.Infrastructure.Repositories;
using SahneBilet.Infrastructure.Services;

namespace SahneBilet.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        services.Configure<JwtSettings>(options =>
        {
            options.Issuer = jwtSection["Issuer"] ?? string.Empty;
            options.Audience = jwtSection["Audience"] ?? string.Empty;
            options.Key = jwtSection["Key"] ?? string.Empty;
            options.ExpireMinutes = int.TryParse(jwtSection["ExpireMinutes"], out var mins) ? mins : 120;
        });

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=sahnebilet.db";
        var provider = (configuration["DatabaseProvider"] ?? "Sqlite").Trim();

        services.AddDbContext<AppDbContext>(options =>
        {
            switch (provider.ToLowerInvariant())
            {
                case "postgres":
                case "postgresql":
                case "npgsql":
                    options.UseNpgsql(
                        NormalizePostgresConnectionString(connectionString),
                        npgsql => npgsql.MigrationsAssembly("SahneBilet.Migrations.Postgres"));
                    break;
                case "sqlserver":
                    options.UseSqlServer(connectionString);
                    break;
                default:
                    options.UseSqlite(connectionString);
                    break;
            }
        });

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<ITicketOrderRepository, TicketOrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<DatabaseSeeder>();

        return services;
    }

    internal static string NormalizePostgresConnectionString(string connectionString)
    {
        var trimmed = connectionString.Trim();
        if (!trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException("PostgreSQL bağlantı dizesi URI biçimi geçersiz.");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432
        };

        var dbName = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        if (!string.IsNullOrWhiteSpace(dbName))
        {
            builder.Database = dbName;
        }

        if (!string.IsNullOrWhiteSpace(uri.UserInfo))
        {
            var userInfoParts = uri.UserInfo.Split(':', 2);
            builder.Username = Uri.UnescapeDataString(userInfoParts[0]);
            if (userInfoParts.Length > 1)
            {
                builder.Password = Uri.UnescapeDataString(userInfoParts[1]);
            }
        }

        if (!string.IsNullOrWhiteSpace(uri.Query))
        {
            var pairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var pair in pairs)
            {
                var kv = pair.Split('=', 2);
                var key = Uri.UnescapeDataString(kv[0]).Trim().ToLowerInvariant();
                var val = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]).Trim() : string.Empty;
                if (string.IsNullOrEmpty(val))
                {
                    continue;
                }

                if (key == "sslmode")
                {
                    var normalizedSsl = val.Replace("-", string.Empty, StringComparison.Ordinal);
                    if (Enum.TryParse<SslMode>(normalizedSsl, ignoreCase: true, out var sslMode))
                    {
                        builder.SslMode = sslMode;
                    }
                }
                else if (key == "channel_binding")
                {
                    if (Enum.TryParse<ChannelBinding>(val, ignoreCase: true, out var channelBinding))
                    {
                        builder.ChannelBinding = channelBinding;
                    }
                }
            }
        }

        return builder.ConnectionString;
    }
}
