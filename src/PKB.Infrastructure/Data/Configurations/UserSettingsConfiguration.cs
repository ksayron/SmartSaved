using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PKB.Domain.Entities;

namespace PKB.Infrastructure.Data.Configurations;

public class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("UserSettings");

        builder.HasKey(s => s.UserId);
        builder.Property(s => s.DefaultTtlDays).HasDefaultValue(90);
        builder.Property(s => s.DigestEnabled).HasDefaultValue(true);
        builder.Property(s => s.DigestDay).HasDefaultValue((short)1);
        builder.Property(s => s.DigestHour).HasDefaultValue((short)10);
        builder.Property(s => s.Timezone).HasMaxLength(64).HasDefaultValue("Europe/Kiev");

        builder.HasOne(s => s.User)
            .WithOne()
            .HasForeignKey<UserSettings>(s => s.UserId);
    }
}
