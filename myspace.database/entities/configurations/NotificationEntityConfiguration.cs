using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace myspace.database.entities.configurations
{
    public sealed class NotificationEntityConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.Property(notification => notification.Error)
                .HasMaxLength(4000);

            builder.HasIndex(notification => new
                {
                    notification.PersonalTaskId,
                    notification.ScheduledTimestamp
                })
                .IsUnique();

            builder.HasIndex(notification => new
            {
                notification.Status,
                notification.ScheduledTimestamp
            });

            builder.HasOne(notification => notification.PersonalTask)
                .WithMany()
                .HasForeignKey(notification => notification.PersonalTaskId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
