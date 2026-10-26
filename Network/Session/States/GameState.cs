using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;
using Serilog;

namespace SurvivalsJourneyServer.Network.Session.States;

/// <summary>
/// Đã chọn nhân vật: xử lý các request về dữ liệu bền của nhân vật (profile, kho đồ, kết quả trận...)
/// và xin vào phòng chơi (backend cấp vé, Dedicated Server chạy phòng).
/// Gameplay trong trận (di chuyển, đánh nhau, sảnh chờ) do Photon Fusion lo, server không đồng bộ.
/// Thêm request mới: thêm tag trong <see cref="MessageTag"/> rồi thêm một nhánh trong <see cref="Handle"/>.
/// State chỉ đọc request và gửi kết quả; luật nghiệp vụ nằm trong các service ở namespace Game.
/// </summary>
public sealed class GameState(Client client, Character character) : IClientState
{
    public ClientStateId State => ClientStateId.Game;

    public Client Client { get; } = client;

    public Character Character { get; } = character;

    private InventoryService Inventory => Client.Server.Inventory;

    private MatchService Matches => Client.Server.Matches;

    private int roomBusy;

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        switch (message.Tag)
        {
            case MessageTag.GetCombatStats:
                Client.MemSend(MessageTag.GetCombatStats, new CombatStatsInfo { Stats = Inventory.CombatStats(Character) });
                break;
            case MessageTag.MoveItem:
                Respond<MoveItemRequest>(message, x => Inventory.Move(Character, x.ItemId, x.Container, x.Slot));
                break;
            case MessageTag.SplitItem:
                Respond<SplitItemRequest>(message, x => Inventory.Split(Character, x.ItemId, x.Quantity, x.Container, x.Slot));
                break;
            case MessageTag.DiscardItem:
                Respond<DiscardItemRequest>(message, x => Inventory.Discard(Character, x.ItemId, x.Quantity));
                break;
            case MessageTag.EquipItem:
                Respond<EquipItemRequest>(message, x => Inventory.Equip(Character, x.ItemId));
                break;
            case MessageTag.UnequipItem:
                Respond<UnequipItemRequest>(message, x => Inventory.Unequip(Character, x.Slot));
                break;
            case MessageTag.ListRooms:
                Client.MemSend(MessageTag.ListRooms, new RoomListResult { Rooms = Matches.ListRooms() });
                break;
            case MessageTag.CreateRoom:
                RespondRoom(MessageTag.CreateRoom, () => Matches.CreateAsync(Character));
                break;
            case MessageTag.JoinRoom:
                var code = message.Reader.MemRead<JoinRoomRequest>()?.Code;
                RespondRoom(MessageTag.JoinRoom, () => Task.FromResult(Matches.Join(Character, code)));
                break;
            case MessageTag.QuickMatch:
                RespondRoom(MessageTag.QuickMatch, () => Matches.QuickMatchAsync(Character));
                break;
        }
    }

    /// <summary>Đọc request, chạy một thao tác túi đồ và trả kết quả về cùng tag với request.</summary>
    private void Respond<TRequest>(Message<MessageTag> message, Func<TRequest, InventoryChange> action)
        where TRequest : class
    {
        var tag = message.Tag;
        var result = new InventoryResult();
        try
        {
            // Gói tin hỏng (không đọc được) thì coi như item không tồn tại.
            var request = message.Reader.MemRead<TRequest>()
                          ?? throw new InvalidException(TextKeys.InventoryItemNotFound);
            var change = action(request);
            result.Success = true;
            result.Items = change.Items.ToArray();
            result.Removed = change.Removed.ToArray();
            result.Gold = change.Gold;
            result.CombatStats = change.CombatStats;
        }
        catch (InvalidException e)
        {
            result.Success = false;
            result.Messages = e.GetMessages(Client);
        }
        catch (Exception e)
        {
            Log.Error(e, "Character {Id} {Tag} thất bại", Character.Id, tag);
            result.Success = false;
            result.Messages = [Client.GetText(TextKeys.AuthError)];
        }

        Client.MemSend(tag, result);
    }

    /// <summary>
    /// Chạy một request xin vào phòng (có thể phải chờ Dedicated Server mở phòng) rồi trả vé về cùng tag.
    /// Mỗi lúc chỉ một request; request đến khi đang chờ bị bỏ qua.
    /// </summary>
    private void RespondRoom(MessageTag tag, Func<Task<RoomTicket>> action)
    {
        if (Interlocked.Exchange(ref roomBusy, 1) == 1)
        {
            return;
        }

        _ = RunAsync();

        async Task RunAsync()
        {
            var result = new RoomTicketResult();
            try
            {
                var ticket = await action();
                result.Success = true;
                result.Code = ticket.Code;
                result.Region = ticket.Region;
                result.Ticket = ticket.Ticket;
            }
            catch (InvalidException e)
            {
                result.Messages = e.GetMessages(Client);
            }
            catch (Exception e)
            {
                Log.Error(e, "Character {Id} {Tag} thất bại", Character.Id, tag);
                result.Messages = [Client.GetText(TextKeys.AuthError)];
            }
            finally
            {
                Volatile.Write(ref roomBusy, 0);
            }

            Client.MemSend(tag, result);
        }
    }

    public void OnClosed()
    {
        Matches.OnPlayerClosed(Character.Id);
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
