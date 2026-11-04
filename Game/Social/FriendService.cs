using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;
using Serilog;

namespace SurvivalsJourneyServer.Game.Social;

/// <summary>
/// Bạn bè: tìm theo tên, gửi / chấp nhận / từ chối lời mời, hủy kết bạn. Ghi thẳng xuống DB (ít khi đổi, không cần
/// write-behind). Bạn bè là hai dòng (A, B) và (B, A) đã Accepted; lời mời là một dòng Pending từ người gửi.
/// <paramref name="online"/> trong các method trả nhân vật đang online (bản RAM, mới nhất) hoặc null.
/// </summary>
public sealed class FriendService(
    IDbContextFactory<AppDbContext> dbFactory,
    MatchService matches,
    IOptionsMonitor<SocialOptions> options)
{
    public async Task<FriendListResult> ListAsync(int me, Func<int, Character?> online)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var rows = await db.Friendships.AsNoTracking()
            .Where(x => x.CharacterId == me || x.FriendId == me)
            .ToListAsync();
        var friends = rows.Where(x => x.CharacterId == me && x.Status == FriendshipStatus.Accepted).Select(x => x.FriendId).ToList();
        var outgoing = rows.Where(x => x.CharacterId == me && x.Status == FriendshipStatus.Pending).Select(x => x.FriendId).ToList();
        var incoming = rows.Where(x => x.FriendId == me && x.Status == FriendshipStatus.Pending).Select(x => x.CharacterId).ToList();
        var ids = friends.Concat(outgoing).Concat(incoming).Distinct().ToList();
        var characters = await db.Characters.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new FriendInfo { CharacterId = c.Id, Name = c.Name, Class = c.Class, Level = c.Level })
            .ToDictionaryAsync(c => c.CharacterId);

        return new FriendListResult
        {
            // Bạn đang online lên trước, rồi cấp cao trước.
            Friends = Infos(friends, characters, online, withRoom: true)
                .OrderByDescending(x => x.Online).ThenByDescending(x => x.Level).ThenBy(x => x.Name).ToArray(),
            Incoming = Infos(incoming, characters, online, withRoom: false).ToArray(),
            Outgoing = Infos(outgoing, characters, online, withRoom: false).ToArray(),
        };
    }

    public async Task<FriendInfo[]> SearchAsync(int me, string? name, Func<int, Character?> online)
    {
        name = (name ?? string.Empty).Trim();
        if (name.Length < 2)
        {
            return [];
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        var found = await db.Characters.AsNoTracking()
            .Where(c => c.Id != me && c.Name.Contains(name))
            .OrderBy(c => c.Name.Length).ThenBy(c => c.Name)
            .Take(Math.Max(1, options.CurrentValue.SearchLimit))
            .Select(c => new FriendInfo { CharacterId = c.Id, Name = c.Name, Class = c.Class, Level = c.Level })
            .ToListAsync();
        foreach (var info in found)
        {
            Refresh(info, online, withRoom: false);
        }

        return found.ToArray();
    }

    /// <summary>Gửi lời mời. Người kia cũng đã mời mình thì thành bạn luôn. Trả về true khi đã thành bạn.</summary>
    public async Task<bool> SendAsync(int me, int target)
    {
        if (target == me)
        {
            throw new InvalidException(TextKeys.FriendSelf);
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        if (!await db.Characters.AnyAsync(c => c.Id == target))
        {
            throw new InvalidException(TextKeys.FriendNotFound);
        }

        var mine = await db.Friendships.FindAsync(me, target);
        if (mine != null)
        {
            throw new InvalidException(mine.Status == FriendshipStatus.Accepted ? TextKeys.FriendAlready : TextKeys.FriendAlreadySent);
        }

        var theirs = await db.Friendships.FindAsync(target, me);
        if (theirs is { Status: FriendshipStatus.Pending })
        {
            await AcceptCoreAsync(db, me, target, theirs);
            return true;
        }

        await EnsureRoomAsync(db, me);
        db.Friendships.Add(new Friendship { CharacterId = me, FriendId = target, Status = FriendshipStatus.Pending, CreatedAt = DateTime.UtcNow });
        await SaveAsync(db, TextKeys.FriendAlreadySent);
        Log.Information("Character {Id} mời kết bạn {Target}", me, target);
        return false;
    }

    /// <summary>Chấp nhận lời mời của <paramref name="from"/>.</summary>
    public async Task AcceptAsync(int me, int from)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var request = await db.Friendships.FindAsync(from, me);
        if (request is not { Status: FriendshipStatus.Pending })
        {
            throw new InvalidException(TextKeys.FriendNoRequest);
        }

        await AcceptCoreAsync(db, me, from, request);
    }

    /// <summary>Từ chối lời mời nhận được, hoặc hủy lời mời mình đã gửi.</summary>
    public async Task DeclineAsync(int me, int other)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var pending = await db.Friendships
            .Where(x => x.Status == FriendshipStatus.Pending
                        && ((x.CharacterId == other && x.FriendId == me) || (x.CharacterId == me && x.FriendId == other)))
            .ToListAsync();
        if (pending.Count == 0)
        {
            throw new InvalidException(TextKeys.FriendNoRequest);
        }

        db.Friendships.RemoveRange(pending);
        await db.SaveChangesAsync();
    }

    /// <summary>Hủy kết bạn (cả hai chiều).</summary>
    public async Task RemoveAsync(int me, int other)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var rows = await db.Friendships
            .Where(x => (x.CharacterId == me && x.FriendId == other) || (x.CharacterId == other && x.FriendId == me))
            .ToListAsync();
        if (rows.Count == 0)
        {
            throw new InvalidException(TextKeys.FriendNotFound);
        }

        db.Friendships.RemoveRange(rows);
        await db.SaveChangesAsync();
        Log.Information("Character {Id} hủy kết bạn {Other}", me, other);
    }

    /// <summary>
    /// Kiểm tra lời mời vào phòng: hai người là bạn, người mời đang ở một phòng chờ, người được mời đang online và
    /// chưa ở phòng đó. Trả về mã phòng.
    /// </summary>
    public async Task<string> CheckInviteAsync(int me, int friend, Func<int, Character?> online)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var row = await db.Friendships.FindAsync(me, friend);
        if (row is not { Status: FriendshipStatus.Accepted })
        {
            throw new InvalidException(TextKeys.FriendNotFound);
        }

        var code = matches.OpenRoomCodeOf(me) ?? throw new InvalidException(TextKeys.FriendInviteNoRoom);
        if (online(friend) == null)
        {
            throw new InvalidException(TextKeys.FriendOffline);
        }

        if (matches.OpenRoomCodeOf(friend) == code)
        {
            throw new InvalidException(TextKeys.FriendInRoom);
        }

        return code;
    }

    /// <summary>Id các bạn đã kết bạn của <paramref name="me"/>.</summary>
    public async Task<List<int>> FriendIdsAsync(int me)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Friendships.AsNoTracking()
            .Where(x => x.CharacterId == me && x.Status == FriendshipStatus.Accepted)
            .Select(x => x.FriendId)
            .ToListAsync();
    }

    private async Task AcceptCoreAsync(AppDbContext db, int me, int from, Friendship request)
    {
        await EnsureRoomAsync(db, me);
        request.Status = FriendshipStatus.Accepted;
        var back = await db.Friendships.FindAsync(me, from);
        if (back == null)
        {
            db.Friendships.Add(new Friendship { CharacterId = me, FriendId = from, Status = FriendshipStatus.Accepted, CreatedAt = DateTime.UtcNow });
        }
        else
        {
            back.Status = FriendshipStatus.Accepted;
        }

        await SaveAsync(db, TextKeys.FriendAlready);
        Log.Information("Character {Id} và {Other} đã kết bạn", me, from);
    }

    private async Task EnsureRoomAsync(AppDbContext db, int me)
    {
        if (await db.Friendships.CountAsync(x => x.CharacterId == me) >= options.CurrentValue.MaxFriends)
        {
            throw new InvalidException(TextKeys.FriendLimit, options.CurrentValue.MaxFriends);
        }
    }

    /// <summary>Hai request cùng lúc có thể chèn trùng khóa: coi như đã có.</summary>
    private static async Task SaveAsync(AppDbContext db, string duplicateKey)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new InvalidException(duplicateKey);
        }
    }

    private IEnumerable<FriendInfo> Infos(List<int> ids, Dictionary<int, FriendInfo> characters, Func<int, Character?> online, bool withRoom)
    {
        foreach (var id in ids)
        {
            if (characters.TryGetValue(id, out var info))
            {
                yield return Refresh(new FriendInfo { CharacterId = info.CharacterId, Name = info.Name, Class = info.Class, Level = info.Level },
                    online, withRoom);
            }
        }
    }

    private FriendInfo Refresh(FriendInfo info, Func<int, Character?> online, bool withRoom)
    {
        if (online(info.CharacterId) is { } character)
        {
            info.Online = true;
            info.Level = character.Level;
        }

        info.RoomCode = withRoom && info.Online ? matches.OpenRoomCodeOf(info.CharacterId) ?? string.Empty : string.Empty;
        return info;
    }
}
