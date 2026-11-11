using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using myspace.database.configuration;
using myspace.database.interfaces;
using myspace.database.repositories;
using myspace.database.repositories.shared;

namespace myspace.database.extensions
{
    public static class DatabaseServiceCollectionExtensions
    {
        public static IServiceCollection AddDatabase(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddOptions<DatabaseConfig>()
                .Bind(configuration.GetSection(DatabaseConfig.SectionName))
                .Validate(
                    databaseConfig => !string.IsNullOrWhiteSpace(databaseConfig.ConnectionString),
                    "Database:ConnectionString is required.")
                .ValidateOnStart();

            services.AddDbContext<MySpaceDbContext>((serviceProvider, options) =>
            {
                var databaseConfig = serviceProvider
                    .GetRequiredService<IOptions<DatabaseConfig>>()
                    .Value;
                var connectionString = Environment.ExpandEnvironmentVariables(databaseConfig.ConnectionString);
                var connectionStringBuilder = new SqliteConnectionStringBuilder(connectionString);
                var databasePath = Path.GetFullPath(connectionStringBuilder.DataSource);
                var databaseDirectory = Path.GetDirectoryName(databasePath)
                    ?? throw new InvalidOperationException("The MySpace database path is invalid.");

                Directory.CreateDirectory(databaseDirectory);
                options.UseSqlite(connectionString);
                options.EnableSensitiveDataLogging(false);
            });

            services.AddScoped(typeof(IRepository<>), typeof(EFRepository<>));
            services.AddScoped<IPersonalTaskRepository, PersonalTaskRepository>();
            return services;
        }
    }
}
