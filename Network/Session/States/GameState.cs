using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Admin;
using SurvivalsJourneyServer.Game.EquipmentFusion;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Game.Lobby;
using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Game.Shop;
using SurvivalsJourneyServer.Game.Social;
using SurvivalsJourneyServer.Game.Upgrade;
using SurvivalsJourneyServer.Game.Warehouse;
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

    private ShopService Shop => Client.Server.Shop;

    private FusionService Fusion => Client.Server.Fusion;

    private UpgradeService Upgrade => Client.Server.Upgrade;
    private WarehouseService Warehouse => Client.Server.Warehouse;
    private AdminService Admin => Client.Server.Admin;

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
            case MessageTag.GetShop:
                Client.MemSend(MessageTag.GetShop, new ShopInfo { Entries = Shop.List(Character).Select(ToInfo).ToArray() });
                break;
            case MessageTag.BuyItem:
                Respond<BuyItemRequest, ShopResult>(message, (x, result) =>
                {
                    var change = Shop.Buy(Character, x.EntryId, x.Quantity);
                    result.EntryId = change.EntryId;
                    result.Bought = change.Bought;
                    return change.Inventory;
                }, saveNow: true);
                break;
            case MessageTag.SellItem:
                Respond<SellItemRequest, ShopResult>(message, (x, _) => Shop.Sell(Character, x.ItemId, x.Quantity), saveNow: true);
                break;
            case MessageTag.GetFusionRules:
                Client.MemSend(MessageTag.GetFusionRules, new FusionRulesInfo { Tiers = Fusion.Tiers.Select(ToInfo).ToArray() });
                break;
            case MessageTag.Fuse:
                Respond<FuseRequest, FuseResult>(message, (x, result) =>
                {
                    var change = Fusion.Fuse(Character, x.ItemIds ?? []);
                    result.Fused = change.Fused;
                    result.ResultTemplateId = change.ResultTemplateId;
                    return change.Inventory;
                }, saveNow: true);
                break;
            case MessageTag.GetUpgradeRules:
                Client.MemSend(MessageTag.GetUpgradeRules, ToInfo(Upgrade.Rules));
                break;
            case MessageTag.UpgradeItem:
                Respond<UpgradeItemRequest, UpgradeResult>(message, (x, result) =>
                {
                    var change = Upgrade.Upgrade(Character, x.ItemId);
                    result.Upgraded = change.Upgraded;
                    result.Level = change.Level;
                    return change.Inventory;
                }, saveNow: true);
                break;
            case MessageTag.GetWarehouse:
                Client.MemSend(MessageTag.GetWarehouse, ToInfo(Warehouse.Info(Character)));
                break;
            case MessageTag.ExpandWarehouse:
                Respond<EmptyMessage, ExpandWarehouseResult>(message, (_, result) =>
                {
                    var (change, warehouse) = Warehouse.Expand(Character);
                    result.Warehouse = ToInfo(warehouse);
                    return change;
                }, saveNow: true);
                break;
            case MessageTag.OpenGiftBox:
                Respond<OpenGiftBoxRequest, OpenGiftBoxResult>(message, (x, result) =>
                {
                    var change = Client.Server.GiftBoxes.Open(Character, x.ItemId, x.Count);
                    result.BoxTemplateId = change.BoxTemplateId;
                    result.Opened = change.Opened;
                    result.RewardGold = change.Gold;
                    result.Rewards = change.Rewards
                        .Select(r => new RewardItem { TemplateId = r.TemplateId, Quantity = r.Quantity })
                        .ToArray();
                    return change.Inventory;
                }, saveNow: true);
                break;
            case MessageTag.GetAdminInfo:
                Client.MemSend(MessageTag.GetAdminInfo, new AdminInfo { IsAdmin = Admin.IsAdmin(Client.UserId) });
                break;
            case MessageTag.Cheat:
                Respond<CheatRequest>(message, Cheat, saveNow: true);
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
            case MessageTag.RejoinMatch:
                RespondRoom(MessageTag.RejoinMatch, () => Task.FromResult(Matches.Rejoin(Character)));
                break;
            case MessageTag.ChatSend:
                SendChat(message.Reader.MemRead<ChatSendRequest>() ?? new ChatSendRequest());
                break;
            case MessageTag.ChatHistory:
                Client.MemSend(MessageTag.ChatHistory, new ChatHistoryResult { Messages = Chat.History(Character.Id) });
                break;
            case MessageTag.GetFriends:
                RunSocial(MessageTag.GetFriends, async () => await Friends.ListAsync(Character.Id, FindOnline));
                break;
            case MessageTag.SearchCharacters:
                var search = message.Reader.MemRead<SearchCharactersRequest>()?.Name;
                RunSocial(MessageTag.SearchCharacters,
                    async () => new SearchCharactersResult { Results = await Friends.SearchAsync(Character.Id, search, FindOnline) });
                break;
            case MessageTag.SendFriendRequest:
                RespondFriend(message, target => Friends.SendAsync(Character.Id, target));
                break;
            case MessageTag.AcceptFriend:
                RespondFriend(message, from => Friends.AcceptAsync(Character.Id, from));
                break;
            case MessageTag.DeclineFriend:
                RespondFriend(message, other => Friends.DeclineAsync(Character.Id, other));
                break;
            case MessageTag.RemoveFriend:
                RespondFriend(message, other => Friends.RemoveAsync(Character.Id, other));
                break;
            case MessageTag.InviteToRoom:
                InviteToRoom(message.Reader.MemRead<FriendActionRequest>()?.CharacterId ?? 0);
                break;
            case MessageTag.LobbyEnter:
                var enter = message.Reader.MemRead<LobbyEnterRequest>() ?? new LobbyEnterRequest();
                Client.MemSend(MessageTag.LobbyEnter, Lobby.Enter(Client, Character, enter.X, enter.Y));
                break;
            case MessageTag.LobbyMove:
                var move = message.Reader.MemRead<LobbyMoveRequest>();
                if (move != null)
                {
                    Lobby.Move(Character.Id, move.X, move.Y, move.Moving, move.FlipX);
                }

                break;
            case MessageTag.LobbyLeave:
                Lobby.Leave(Character.Id);
                break;
            case MessageTag.GetLeaderboard:
                var friendsOnly = message.Reader.MemRead<LeaderboardRequest>()?.FriendsOnly ?? false;
                RunSocial(MessageTag.GetLeaderboard, async () => await Leaderboard.GetAsync(Character, friendsOnly, FindOnline));
                break;
        }
    }

    private FriendService Friends => Client.Server.Friends;
    private ChatService Chat => Client.Server.Chat;
    private LobbyService Lobby => Client.Server.Lobby;

    /// <summary>
    /// Gửi một tin chat: kênh chung tới mọi người đang trong game, kênh phòng tới những người cùng phòng,
    /// tin riêng tới người nhận và chính mình.
    /// Trả ChatSendResult về cùng tag (lỗi: rỗng, gửi quá nhanh, không phải bạn, bạn offline).
    /// </summary>
    private void SendChat(ChatSendRequest request)
    {
        _ = RunAsync();

        async Task RunAsync()
        {
            var result = new ChatSendResult();
            try
            {
                ChatMessage chat;
                int[] roomMembers = [];
                switch (request.Channel)
                {
                    case ChatChannel.Private:
                        chat = await Chat.SendPrivateAsync(Character, request.ToId, request.Text, FindOnline);
                        break;
                    case ChatChannel.Room:
                        (chat, roomMembers) = Chat.SendRoom(Character, request.Text);
                        break;
                    default:
                        chat = Chat.SendWorld(Character, request.Text);
                        break;
                }

                var receivers = Client.Server.GetClients().Where(x => x.Character != null && chat.Channel switch
                {
                    ChatChannel.World => true,
                    ChatChannel.Room => roomMembers.Contains(x.Character.Id),
                    _ => x.Character.Id == chat.FromId || x.Character.Id == chat.ToId,
                });
                foreach (var client in receivers)
                {
                    client.MemSend(MessageTag.ChatMessage, chat);
                }

                result.Success = true;
            }
            catch (InvalidException e)
            {
                result.Messages = e.GetMessages(Client);
            }
            catch (Exception e)
            {
                Log.Error(e, "Character {Id} gửi chat thất bại", Character.Id);
                result.Messages = [Client.GetText(TextKeys.AuthError)];
            }

            Client.MemSend(MessageTag.ChatSend, result);
        }
    }
    private LeaderboardService Leaderboard => Client.Server.Leaderboard;

    /// <summary>Nhân vật đang được một phiên giữ trong RAM (đang online), hoặc null.</summary>
    private Character? FindOnline(int characterId)
        => Client.Server.GetClients().Select(x => x.Character).FirstOrDefault(x => x?.Id == characterId);

    /// <summary>Chạy một truy vấn bạn bè / xếp hạng (đọc DB) rồi trả kết quả về cùng tag; lỗi thì trả kết quả rỗng.</summary>
    private void RunSocial<T>(MessageTag tag, Func<Task<T>> query) where T : class, new()
    {
        _ = RunAsync();

        async Task RunAsync()
        {
            T result;
            try
            {
                result = await query();
            }
            catch (Exception e)
            {
                Log.Error(e, "Character {Id} {Tag} thất bại", Character.Id, tag);
                result = new T();
            }

            Client.MemSend(tag, result);
        }
    }

    /// <summary>Mời một bạn đang online vào phòng chờ mình đang ở: người đó nhận RoomInviteMessage.</summary>
    private void InviteToRoom(int friend)
    {
        _ = RunAsync();

        async Task RunAsync()
        {
            var result = new FriendActionResult();
            try
            {
                var code = await Friends.CheckInviteAsync(Character.Id, friend, FindOnline);
                var invite = new RoomInviteMessage { FromId = Character.Id, FromName = Character.Name, Code = code };
                foreach (var client in Client.Server.GetClients().Where(x => x.Character?.Id == friend))
                {
                    client.MemSend(MessageTag.RoomInvite, invite);
                }

                result.Success = true;
                Log.Information("Character {Id} mời {Friend} vào phòng {Code}", Character.Id, friend, code);
            }
            catch (InvalidException e)
            {
                result.Messages = e.GetMessages(Client);
            }
            catch (Exception e)
            {
                Log.Error(e, "Character {Id} mời {Friend} vào phòng thất bại", Character.Id, friend);
                result.Messages = [Client.GetText(TextKeys.AuthError)];
            }

            Client.MemSend(MessageTag.InviteToRoom, result);
        }
    }

    /// <summary>
    /// Một thao tác bạn bè với nhân vật trong request: trả kết quả kèm danh sách mới cùng tag, rồi báo người kia
    /// (nếu đang online) để họ tải lại danh sách.
    /// </summary>
    private void RespondFriend(Message<MessageTag> message, Func<int, Task> action)
    {
        var tag = message.Tag;
        var other = message.Reader.MemRead<FriendActionRequest>()?.CharacterId ?? 0;
        _ = RunAsync();

        async Task RunAsync()
        {
            var result = new FriendActionResult();
            try
            {
                await action(other);
                result.Success = true;
                result.List = await Friends.ListAsync(Character.Id, FindOnline);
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

            Client.MemSend(tag, result);
            if (result.Success)
            {
                foreach (var client in Client.Server.GetClients().Where(x => x.Character?.Id == other))
                {
                    client.MemSend(MessageTag.FriendUpdate, new EmptyMessage());
                }
            }
        }
    }

    /// <summary>Đọc request, chạy một thao tác túi đồ và trả kết quả về cùng tag với request.</summary>
    private void Respond<TRequest>(Message<MessageTag> message, Func<TRequest, InventoryChange> action, bool saveNow = false)
        where TRequest : class
        => Respond<TRequest, InventoryResult>(message, (x, _) => action(x), saveNow);

    /// <summary>Quyền admin kiểm tra ở server cho từng lệnh, client ẩn/hiện menu chỉ để hiển thị.</summary>
    private InventoryChange Cheat(CheatRequest request)
    {
        if (!Admin.IsAdmin(Client.UserId))
        {
            Log.Warning("User {UserId} (character {Id}) gửi lệnh cheat khi không phải admin", Client.UserId, Character.Id);
            throw new InvalidException(TextKeys.AdminForbidden);
        }

        var userId = Client.UserId!.Value;
        return request.Type switch
        {
            CheatType.Item => Admin.GiveItem(Character, userId, request.TemplateId, (int)Math.Clamp(request.Amount, 0, int.MaxValue)),
            CheatType.Currency => Admin.ChangeCurrency(Character, userId, request.Currency, request.Amount),
            _ => throw new InvalidException(TextKeys.InventoryInvalidQuantity),
        };
    }

    /// <summary>
    /// Đọc request, chạy thao tác (có thể ghi thêm vào kết quả) rồi trả về cùng tag với request.
    /// <paramref name="saveNow"/>: giao dịch tiền (mua, bán) thì lưu DB ngay thay vì chờ chu kỳ.
    /// </summary>
    private void Respond<TRequest, TResult>(
        Message<MessageTag> message,
        Func<TRequest, TResult, InventoryChange> action,
        bool saveNow = false)
        where TRequest : class
        where TResult : InventoryResult, new()
    {
        var tag = message.Tag;
        var result = new TResult();
        try
        {
            // Gói tin hỏng (không đọc được) thì coi như item không tồn tại.
            var request = message.Reader.MemRead<TRequest>()
                          ?? throw new InvalidException(TextKeys.InventoryItemNotFound);
            var change = action(request, result);
            result.Success = true;
            result.Items = change.Items.ToArray();
            result.Removed = change.Removed.ToArray();
            result.Gold = change.Gold;
            result.Gem = change.Gem;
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
        if (saveNow && result.Success)
        {
            _ = SaveNowAsync(tag);
        }
    }

    private async Task SaveNowAsync(MessageTag tag)
    {
        try
        {
            await Client.Server.Persistence.SaveNowAsync(Character);
        }
        catch (Exception e)
        {
            // Dữ liệu vẫn nằm trong RAM và được lưu lại ở chu kỳ sau.
            Log.Error(e, "Character {Id}: lưu ngay sau {Tag} thất bại", Character.Id, tag);
        }
    }

    private static WarehouseInfo ToInfo(WarehouseState x) => new()
    {
        Slots = x.Slots,
        MaxSlots = x.MaxSlots,
        SlotsPerExpand = x.SlotsPerExpand,
        NextExpandCost = x.NextExpandCost,
    };

    private static UpgradeRulesInfo ToInfo(UpgradeOptions x) => new()
    {
        MaxLevel = x.MaxLevel,
        BonusPerLevel = x.BonusPerLevel,
        MaterialTemplateId = x.MaterialTemplateId,
        Steps = x.Steps.Select(s => new UpgradeStepInfo
        {
            Level = s.Level,
            Materials = s.Materials,
            Gold = s.Gold,
            SuccessRate = s.SuccessRate,
            DropOnFail = s.DropOnFail,
        }).ToArray(),
    };

    private static FusionTierInfo ToInfo(FusionTier x) => new()
    {
        From = x.From,
        Count = x.Count,
        Currency = x.Currency,
        Cost = x.Cost,
        SuccessRate = x.SuccessRate,
    };

    private static ShopEntryInfo ToInfo((ShopEntry Entry, int Bought) x) => new()
    {
        Id = x.Entry.Id,
        TemplateId = x.Entry.TemplateId,
        Currency = x.Entry.Currency,
        Price = x.Entry.Price,
        Limit = x.Entry.Limit,
        LimitPeriod = x.Entry.LimitPeriod,
        Bought = x.Bought,
    };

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
        Lobby.Leave(Character.Id);
        Matches.OnPlayerClosed(Character.Id);
    }

    /// <summary>Rớt mạng: rời map sảnh ngay; kết nối lại được thì client tự gửi LobbyEnter lần nữa.</summary>
    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
        Lobby.Leave(Character.Id);
    }

    public void OnLeave()
    {
        Lobby.Leave(Character.Id);
    }
}
