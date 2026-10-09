using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.Configurations;

public class LocalAccountConf : IEntityTypeConfiguration<LocalAccount>
{
    public void Configure(EntityTypeBuilder<LocalAccount> builder)
    {
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.Username)
            .HasMaxLength(32)
            .IsRequired();
        builder.HasIndex(x => x.Username)
            .IsUnique();
        builder.Property(x => x.PasswordHash)
            .HasMaxLength(128)
            .IsRequired();
        builder.HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<LocalAccount>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
