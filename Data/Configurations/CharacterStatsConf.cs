using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.Configurations;

public class CharacterStatsConf : IEntityTypeConfiguration<CharacterStats>
{
    public void Configure(EntityTypeBuilder<CharacterStats> builder)
    {
        builder.HasKey(x => x.CharId);
        builder.HasOne<Character>()
            .WithOne(x => x.Stats)
            .HasForeignKey<CharacterStats>(x => x.CharId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
