using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Newtonsoft.Json;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.Configurations;

public class ItemConf : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        builder.HasIndex(x => x.OwnerId);
        builder.HasIndex(x => new
        {
            x.OwnerId,
            x.Container
        });
        // Không unique: lưu write-behind chỉ ghi trạng thái cuối, hai item đổi chỗ cho nhau sẽ tạo
        // hai câu UPDATE mà thứ tự không đảm bảo, unique index sẽ chặn. InventoryService giữ quy tắc một ô một item.
        builder.HasIndex(x => new
        {
            x.OwnerId,
            x.Container,
            x.Slot
        });
        builder.HasOne<Character>()
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ItemTemplate>()
            .WithMany()
            .HasForeignKey(x => x.TemplateId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.Property(x => x.Attrs)
            .HasColumnType(Const.Json)
            .HasConversion(
                x => JsonConvert.SerializeObject(x),
                x => JsonConvert.DeserializeObject<ItemAttrs>(x));
    }
}