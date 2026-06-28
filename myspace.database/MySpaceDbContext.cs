using Microsoft.EntityFrameworkCore;
using myspace.database.entities;
using myspace.database.entities.validators;

namespace myspace.database
{
    public class MySpaceDbContext : DbContext
    {
        public DbSet<PersonalTask> PersonalTasks { get; set; }

        public MySpaceDbContext(DbContextOptions<MySpaceDbContext> options) : base(options)
        {
        }
        public override int SaveChanges()
        {
                ChangeTracker
                .Entries<PersonalTask>()
                .Validate();

            return base.SaveChanges();
        }
    }
}
