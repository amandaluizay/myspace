using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace myspace.database.entities.configurations
{
    public sealed class OutboxMessageEntityConfiguration : IEntityTypeConfiguration<OutboxMessage>
    {
        public void Configure(EntityTypeBuilder<OutboxMessage> builder)
        {
            builder.Property(message => message.Type)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(message => message.Exchange)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(message => message.RoutingKey)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(message => message.Payload)
                .IsRequired();

            builder.Property(message => message.Error)
                .HasMaxLength(4000);

            builder.HasIndex(message => new
            {
                message.Status,
                message.NextAttemptAtUtc,
                message.CreatedTimestamp
            });
        }
    }
}
