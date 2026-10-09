using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.Configurations;

public class CharacterConf : IEntityTypeConfiguration<Character>
{
    public void Configure(EntityTypeBuilder<Character> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name)
            .HasMaxLength(32)
            .IsRequired();
        builder.HasIndex(x => x.Name)
            .IsUnique();
        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<Character>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

    }
}
