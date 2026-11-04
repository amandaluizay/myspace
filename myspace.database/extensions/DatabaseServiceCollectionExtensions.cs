using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using myspace.database.interfaces;
using myspace.database.repositories;
using myspace.database.repositories.shared;

namespace myspace.database.extensions
{
    public static class DatabaseServiceCollectionExtensions
    {
        public static IServiceCollection AddDatabase(
        this IServiceCollection services)
        {
            var databasePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MySpace",
                "myspace.db");

            Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

            services.AddDbContext<MySpaceDbContext>(options =>
            {
                options.UseSqlite($"Data Source={databasePath}");
                options.EnableSensitiveDataLogging(false);
            });

            services.AddScoped(typeof(IRepository<>), typeof(EFRepository<>));
            services.AddScoped<IPersonalTaskRepository, PersonalTaskRepository>();
            return services;
        }
    }
}
