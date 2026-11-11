using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace myspace.database.extensions
{
    public static class DatabaseMigrationExtensions
    {
        public static void MigrateDatabase(this IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<MySpaceDbContext>();
            database.Database.Migrate();
        }
    }
}
