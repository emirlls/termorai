using Termorai.Constants;
using Termorai.Entities.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Termorai.Configurations.Notifications;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable(TermoraiDbProperties.DbTablePrefix + DatabaseConstants.Tables.Notifications, TermoraiDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(n => n.Kind).HasConversion<string>().HasMaxLength(NotificationConstants.KindMaxLength).IsRequired();
        builder.Property(n => n.Subject).HasMaxLength(NotificationConstants.SubjectMaxLength);
        builder.Property(n => n.FailureCode).HasMaxLength(NotificationConstants.FailureCodeMaxLength);
        builder.Ignore(n => n.IsRead);

        builder.HasIndex(n => new { n.UserId, n.CreationTime });
        builder.HasIndex(n => n.CreationTime);
    }
}
