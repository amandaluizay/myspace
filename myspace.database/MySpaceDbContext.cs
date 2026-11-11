using Microsoft.EntityFrameworkCore;
using myspace.database.entities;
using myspace.database.entities.validators;

namespace myspace.database
{
    public class MySpaceDbContext : DbContext
    {
        public DbSet<PersonalTask> PersonalTasks { get; set; }
        public DbSet<OutboxMessage> OutboxMessages { get; set; }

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

            modelBuilder.Entity<PersonalTask>()
                .HasIndex(task => new { task.ParentTaskId, task.StartTimestamp })
                .IsUnique()
                .HasFilter("\"ParentTaskId\" IS NOT NULL");

            modelBuilder.Entity<PersonalTask>()
                .HasOne(task => task.ParentTask)
                .WithMany()
                .HasForeignKey(task => task.ParentTaskId);

            modelBuilder.Entity<PersonalTask>()
                .HasOne(task => task.RescheduledTask)
                .WithMany()
                .HasForeignKey(task => task.RescheduledId);

            modelBuilder.Entity<OutboxMessage>(entity =>
            {
                entity.Property(message => message.Type)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(message => message.Exchange)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(message => message.RoutingKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(message => message.Payload)
                    .IsRequired();

                entity.Property(message => message.Error)
                    .HasMaxLength(4000);

                entity.HasIndex(message => new
                {
                    message.Status,
                    message.NextAttemptAtUtc,
                    message.CreatedTimestamp
                });
            });
        }

        private void ValidatePersonalTasks()
        {
            ChangeTracker
                .Entries<PersonalTask>()
                .Validate();
        }
    }
}
