using Microsoft.EntityFrameworkCore;
using Serilog;
using SurvivalsJourneyServer.Data.Models;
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

    private async Task<Character?> FindCharacterAsync(int characterId)
    {
        var online = client.Server.GetClients().Select(x => x.Character).FirstOrDefault(x => x?.Id == characterId);
        if (online != null)
        {
            return online;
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
