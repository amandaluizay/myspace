using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace myspace.database.entities.configurations
{
    public sealed class PersonalTaskEntityConfiguration : IEntityTypeConfiguration<PersonalTask>
    {
        public void Configure(EntityTypeBuilder<PersonalTask> builder)
        {
            builder.HasIndex(task => new { task.ParentTaskId, task.StartTimestamp })
                .IsUnique()
                .HasFilter("\"ParentTaskId\" IS NOT NULL");

            builder.HasOne(task => task.ParentTask)
                .WithMany()
                .HasForeignKey(task => task.ParentTaskId);

            builder.HasOne(task => task.RescheduledTask)
                .WithMany()
                .HasForeignKey(task => task.RescheduledId);
        }
    }
}
