using Microsoft.EntityFrameworkCore;
using myspace.database.entities;
using myspace.database.entities.validators;

namespace myspace.database
{
    public class MySpaceDbContext : DbContext
    {
        public DbSet<PersonalTask> PersonalTasks { get; set; }
        public DbSet<OutboxMessage> OutboxMessages { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        public MySpaceDbContext(DbContextOptions<MySpaceDbContext> options) : base(options)
        {
        }
        public override int SaveChanges()
        {
            ValidatePersonalTasks();

            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ValidatePersonalTasks();

            return base.SaveChangesAsync(cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(MySpaceDbContext).Assembly);
        }

        private void ValidatePersonalTasks()
        {
            ChangeTracker
                .Entries<PersonalTask>()
                .Validate();
        }
    }
}
