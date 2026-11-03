using Microsoft.EntityFrameworkCore;
using Serilog;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Data.Persistence;
using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Network.Messages;

namespace SurvivalsJourneyServer.Network.Session.States;

/// <summary>
/// Kết nối của một Dedicated Server (Photon Fusion) đã đăng nhập bằng secret chung.
/// Server nhận phòng qua MessageTag.AssignMatch và báo lại trạng thái phòng; không có nhân vật hay dữ liệu bền.
/// Phiên đóng hẳn (hết thời gian chờ kết nối lại) thì phòng đang chạy trên server bị đóng.
/// </summary>
public sealed class GameServerState(Client client, GameServer server) : IClientState
{
    public ClientStateId State => ClientStateId.GameServer;

    public GameServer Server { get; } = server;

    private MatchService Matches => client.Server.Matches;

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        switch (message.Tag)
        {
            case MessageTag.MatchReady when message.Reader.MemRead<MatchReadyMessage>() is { } ready:
                Matches.OnMatchReady(Server, ready);
                break;
            case MessageTag.MatchPlayers when message.Reader.MemRead<MatchPlayersMessage>() is { } players:
                Matches.OnMatchPlayers(Server, players);
                break;
            case MessageTag.MatchStarted when message.Reader.MemRead<MatchEventMessage>() is { } started:
                Matches.OnMatchStarted(Server, started);
                break;
            case MessageTag.MatchClosed when message.Reader.MemRead<MatchEventMessage>() is { } closed:
                Matches.OnMatchClosed(Server, closed);
                break;
            case MessageTag.GetCombatSnapshot when message.Reader.MemRead<CombatSnapshotRequest>() is { } request:
                _ = SendCombatSnapshotAsync(request);
                break;
            case MessageTag.MatchResult when message.Reader.MemRead<MatchResultMessage>() is { } report:
                _ = GrantRewardsAsync(report);
                break;
        }
    }

    /// <summary>
    /// Chỉ số chiến đấu (gốc + đồ đang mặc, đã tính cấp nâng cấp) của nhân vật trong phòng của server này.
    /// Nhân vật đang online thì lấy bản trong RAM (mới nhất); không thì đọc DB, chỉ đọc.
    /// </summary>
    private async Task SendCombatSnapshotAsync(CombatSnapshotRequest request)
    {
        var result = new CombatSnapshotResult { MatchId = request.MatchId, CharacterId = request.CharacterId };
        try
        {
            if (Matches.HasPlayer(Server, request.MatchId, request.CharacterId)
                && await FindCharacterAsync(request.CharacterId) is { } character)
            {
                result.Snapshot = client.Server.CombatStats.CreateSnapshot(character);
                result.Success = true;
            }
            else
            {
                Log.Warning("Server {Server}: không có snapshot cho character {Id} ở match {Match}",
                    Server.Id, request.CharacterId, request.MatchId);
            }
        }
        catch (Exception e)
        {
            Log.Error(e, "Server {Server}: tạo snapshot cho character {Id} thất bại", Server.Id, request.CharacterId);
        }

        client.MemSend(MessageTag.GetCombatSnapshot, result);
    }

    /// <summary>
    /// Cộng phần thưởng cuối trận cho từng nhân vật đã chơi trong phòng (mỗi phòng chỉ nhận một báo cáo).
    /// Nhân vật online được cộng trong RAM và báo ngay cho người chơi; offline thì load từ DB, cộng rồi lưu.
    /// </summary>
    private async Task GrantRewardsAsync(MatchResultMessage report)
    {
        var rewards = report.Players ?? [];
        var accepted = Matches.ClaimRewards(Server, report.MatchId, rewards.Select(x => x.CharacterId));
        if (accepted.Length == 0)
        {
            Log.Warning("Server {Server}: bỏ qua báo cáo phần thưởng của match {Match} ({Count} người)",
                Server.Id, report.MatchId, rewards.Length);
            return;
        }

        Log.Information("Match {Match} kết thúc ({Outcome}, {Waves} đợt, cấp đội {Level}): cộng thưởng cho {Count} nhân vật",
            report.MatchId, report.Victory ? "thắng" : "thua", report.WavesCleared, report.TeamLevel, accepted.Length);
        foreach (var characterId in accepted)
        {
            var reward = rewards.First(x => x.CharacterId == characterId);
            try
            {
                await GrantRewardAsync(report, reward);
            }
            catch (Exception e)
            {
                Log.Error(e, "Match {Match}: cộng thưởng cho character {Id} thất bại", report.MatchId, characterId);
            }
        }
    }

    private async Task GrantRewardAsync(MatchResultMessage report, MatchPlayerReward reward)
    {
        if (FindOnline(reward.CharacterId) is { } online)
        {
            await GrantOnlineAsync(online, report, reward);
            return;
        }

        int? userId;
        await using (var db = await client.Server.Db.CreateDbContextAsync())
        {
            userId = await db.Characters
                .Where(c => c.Id == reward.CharacterId)
                .Select(c => (int?)c.UserId)
                .FirstOrDefaultAsync();
        }

        if (userId == null)
        {
            Log.Warning("Match {Match}: không tìm thấy character {Id} để cộng thưởng", report.MatchId, reward.CharacterId);
            return;
        }

        await client.Server.RunForUserAsync(userId.Value, async () =>
        {
            // Phiên vừa đăng nhập có thể đang load nhân vật (đã qua lượt chờ trước khi việc này bắt đầu): chờ nó gắn xong
            // để cộng vào bản trong RAM, không thì bản đó sẽ ghi đè phần thưởng lưu offline.
            for (var attempt = 0; attempt < 20 && FindOnline(reward.CharacterId) == null
                 && client.Server.GetClients().Any(x => x.UserId == userId && x.Character == null); attempt++)
            {
                await Task.Delay(100);
            }

            if (FindOnline(reward.CharacterId) is { } owner)
            {
                await GrantOnlineAsync(owner, report, reward);
                return;
            }

            var character = await LoadCharacterAsync(reward.CharacterId);
            if (character == null)
            {
                return;
            }

            client.Server.MatchRewards.Grant(character, report.MatchId, report.Victory, reward);
            await client.Server.Persistence.SaveNowAsync(character);
            if (((IPersistentEntity)character).Persistence.HasPendingChanges)
            {
                Log.Error("Match {Match}: lưu phần thưởng của character {Id} (offline) thất bại",
                    report.MatchId, reward.CharacterId);
            }
        });
    }

    private async Task GrantOnlineAsync((Client Owner, Character Character) online, MatchResultMessage report, MatchPlayerReward reward)
    {
        var result = client.Server.MatchRewards.Grant(online.Character, report.MatchId, report.Victory, reward);
        online.Owner.MemSend(MessageTag.MatchReward, result);
        await client.Server.Persistence.SaveNowAsync(online.Character);
    }

    /// <summary>Nhân vật đang được một phiên giữ trong RAM (kể cả phiên đang chờ kết nối lại).</summary>
    private (Client Owner, Character Character)? FindOnline(int characterId)
    {
        foreach (var other in client.Server.GetClients())
        {
            if (other.Character is { } character && character.Id == characterId)
            {
                return (other, character);
            }
        }

        return null;
    }

    /// <summary>Load đủ nhân vật (như lúc vào game) để sửa rồi lưu; chỉ dùng khi nhân vật offline.</summary>
    private async Task<Character?> LoadCharacterAsync(int characterId)
    {
        await using var db = await client.Server.Db.CreateDbContextAsync();
        var character = await db.Characters
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Stats)
            .Include(c => c.Items)
            .Include(c => c.ShopPurchases)
            .FirstOrDefaultAsync(c => c.Id == characterId);
        if (character != null)
        {
            client.Server.Items.BindTemplates(character.Items);
            client.Server.Warehouse.Normalize(character);
        }

        return character;
    }

    private async Task<Character?> FindCharacterAsync(int characterId)
    {
        if (FindOnline(characterId) is { } online)
        {
            return online.Character;
        }

        await using var db = await client.Server.Db.CreateDbContextAsync();
        var character = await db.Characters
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Stats)
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == characterId);
        if (character != null)
        {
            client.Server.Items.BindTemplates(character.Items);
        }

        return character;
    }

    public void OnClosed()
    {
        Matches.UnregisterServer(Server);
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
