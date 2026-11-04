using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Network.Messages;

namespace SurvivalsJourneyServer.Game.Social;

/// <summary>
/// Bảng xếp hạng theo cấp rồi exp (bằng nhau thì nhân vật tạo trước đứng trên). Đọc từ DB; nhân vật đang online
/// dùng số trong RAM (mới hơn DB vì lưu write-behind), nên thứ tự trong top có thể lệch vài giây với DB.
/// </summary>
public sealed class LeaderboardService(
    IDbContextFactory<AppDbContext> dbFactory,
    FriendService friends,
    IOptionsMonitor<SocialOptions> options)
{
    public async Task<LeaderboardResult> GetAsync(Character me, bool friendsOnly, Func<int, Character?> online)
    {
        List<int>? ids = null;
        if (friendsOnly)
        {
            ids = await friends.FriendIdsAsync(me.Id);
            ids.Add(me.Id);
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        var query = db.Characters.AsNoTracking();
        if (ids != null)
        {
            query = query.Where(c => ids.Contains(c.Id));
        }

        var size = Math.Max(1, options.CurrentValue.LeaderboardSize);
        var top = await query
            .OrderByDescending(c => c.Level).ThenByDescending(c => c.Exp).ThenBy(c => c.Id)
            .Take(size)
            .Select(c => new LeaderboardEntry { CharacterId = c.Id, Name = c.Name, Class = c.Class, Level = c.Level, Exp = c.Exp })
            .ToListAsync();

        // Số trong RAM của người đang online mới hơn DB.
        foreach (var entry in top)
        {
            if (online(entry.CharacterId) is { } character)
            {
                entry.Level = character.Level;
                entry.Exp = character.Exp;
            }
        }

        var level = me.Level;
        var exp = me.Exp;
        var meId = me.Id;
        var above = await query.CountAsync(c => c.Id != meId
            && (c.Level > level || (c.Level == level && (c.Exp > exp || (c.Exp == exp && c.Id < meId)))));
        var mine = new LeaderboardEntry { CharacterId = me.Id, Name = me.Name, Class = me.Class, Level = level, Exp = exp };

        top.RemoveAll(x => x.CharacterId == meId);
        top.Add(mine);
        top = top.OrderByDescending(x => x.Level).ThenByDescending(x => x.Exp).ThenBy(x => x.CharacterId).ToList();
        if (above >= size)
        {
            top.Remove(mine);
        }

        for (var index = 0; index < top.Count; index++)
        {
            top[index].Rank = index + 1;
        }

        mine.Rank = above < size ? mine.Rank : above + 1;
        return new LeaderboardResult { FriendsOnly = friendsOnly, Entries = top.Take(size).ToArray(), Me = mine };
    }
}
