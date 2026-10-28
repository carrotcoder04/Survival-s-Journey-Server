using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.Configurations;

public class ShopPurchaseConf : IEntityTypeConfiguration<ShopPurchase>
{
    public void Configure(EntityTypeBuilder<ShopPurchase> builder)
    {
        builder.HasKey(x => new
        {
            x.CharacterId,
            x.EntryId
        });
        builder.HasOne<Character>()
            .WithMany(x => x.ShopPurchases)
            .HasForeignKey(x => x.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
