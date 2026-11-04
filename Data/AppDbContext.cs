using Microsoft.EntityFrameworkCore;
using SurvivalsJourneyServer.Data.Configurations;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<LocalAccount> LocalAccounts => Set<LocalAccount>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<CharacterStats> Stats => Set<CharacterStats>();
    public DbSet<ItemTemplate> ItemTemplates => Set<ItemTemplate>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ShopPurchase> ShopPurchases => Set<ShopPurchase>();
    public DbSet<Friendship> Friendships => Set<Friendship>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfiguration(new UserConf());
        builder.ApplyConfiguration(new LocalAccountConf());
        builder.ApplyConfiguration(new CharacterConf());
        builder.ApplyConfiguration(new CharacterStatsConf());
        builder.ApplyConfiguration(new ItemTemplateConf());
        builder.ApplyConfiguration(new ItemConf());
        builder.ApplyConfiguration(new ShopPurchaseConf());
        builder.ApplyConfiguration(new FriendshipConf());
    }
}
