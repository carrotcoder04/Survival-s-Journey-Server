using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;
using Serilog;

namespace SurvivalsJourneyServer.Network.Session.States;

/// <summary>
/// Đã chọn nhân vật: xử lý các request về dữ liệu bền của nhân vật (profile, kho đồ, kết quả trận...).
/// Gameplay trong trận (di chuyển, đánh nhau, phòng) do Photon Fusion lo, server không đồng bộ.
/// Thêm request mới: thêm tag trong <see cref="MessageTag"/> rồi thêm một nhánh trong <see cref="Handle"/>.
/// State chỉ đọc request và gửi kết quả; luật nghiệp vụ nằm trong các service ở namespace Game.
/// </summary>
public sealed class GameState(Client client, Character character) : IClientState
{
    public ClientStateId State => ClientStateId.Game;

    public Client Client { get; } = client;

    public Character Character { get; } = character;

    private InventoryService Inventory => Client.Server.Inventory;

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

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
