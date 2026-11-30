namespace SurvivalsJourneyServer.Localizations;

/// <summary>Key của các câu trong Resources/Localizations/*.json.</summary>
public static class TextKeys
{
    public const string ConnectSuccess = "connect.success";

    /// <summary>{0}: tên ngôn ngữ mới.</summary>
    public const string LanguageChanged = "language.changed";
    public const string LanguageUnsupported = "language.unsupported";

    public const string AuthLoginSuccess = "auth.login_success";
    public const string AuthRegisterSuccess = "auth.register_success";
    public const string AuthInvalidUsername = "auth.invalid_username";

    /// <summary>{0}: độ dài tối thiểu, {1}: độ dài tối đa.</summary>
    public const string AuthInvalidPassword = "auth.invalid_password";
    public const string AuthWrongCredentials = "auth.wrong_credentials";
    public const string AuthUsernameTaken = "auth.username_taken";
    public const string AuthAlreadyOnline = "auth.already_online";
    public const string AuthError = "auth.error";

    public const string CharacterInvalidName = "character.invalid_name";
    public const string CharacterNameTaken = "character.name_taken";
    public const string CharacterAlreadyExists = "character.already_exists";
    public const string CharacterNone = "character.none";
    public const string CharacterCreated = "character.created";
    public const string CharacterInvalidClass = "character.invalid_class";

    public const string AdminForbidden = "admin.forbidden";

    public const string InventoryItemNotFound = "inventory.item_not_found";
    public const string InventoryInvalidSlot = "inventory.invalid_slot";
    public const string InventoryInvalidQuantity = "inventory.invalid_quantity";
    public const string InventorySlotOccupied = "inventory.slot_occupied";
    public const string InventoryBagFull = "inventory.bag_full";
    public const string InventoryItemEquipped = "inventory.item_equipped";
    public const string InventoryCannotEquip = "inventory.cannot_equip";
    public const string InventorySlotEmpty = "inventory.slot_empty";

    /// <summary>{0}: cấp yêu cầu.</summary>
    public const string InventoryLevelRequired = "inventory.level_required";
    public const string InventoryWrongClass = "inventory.wrong_class";

    public const string CurrencyNotEnoughGold = "currency.not_enough_gold";
    public const string CurrencyNotEnoughGem = "currency.not_enough_gem";

    public const string ShopEntryNotFound = "shop.entry_not_found";
    public const string ShopInvalidQuantity = "shop.invalid_quantity";

    /// <summary>{0}: số lần còn được mua.</summary>
    public const string ShopLimitReached = "shop.limit_reached";
    public const string ShopCannotSell = "shop.cannot_sell";

    public const string FusionInvalidItems = "fusion.invalid_items";

    /// <summary>{0}: số món cần.</summary>
    public const string FusionInvalidCount = "fusion.invalid_count";
    public const string FusionMaxRarity = "fusion.max_rarity";
    public const string FusionNoResult = "fusion.no_result";

    public const string UpgradeNotEquipment = "upgrade.not_equipment";
    public const string UpgradeMaxLevel = "upgrade.max_level";
    public const string UpgradeNotEnoughMaterials = "upgrade.not_enough_materials";

    public const string WarehouseMaxSlots = "warehouse.max_slots";

    public const string GiftBoxCannotOpen = "giftbox.cannot_open";

    public const string FriendNotFound = "friend.not_found";
    public const string FriendSelf = "friend.self";
    public const string FriendAlready = "friend.already";
    public const string FriendAlreadySent = "friend.already_sent";
    public const string FriendNoRequest = "friend.no_request";
    public const string FriendInviteNoRoom = "friend.invite_no_room";
    public const string FriendOffline = "friend.offline";
    public const string FriendInRoom = "friend.in_room";

    public const string ChatEmpty = "chat.empty";
    public const string ChatTooFast = "chat.too_fast";
    public const string ChatNoRoom = "chat.no_room";

    /// <summary>{0}: số bạn tối đa.</summary>
    public const string FriendLimit = "friend.limit";

    public const string RoomNoServer = "room.no_server";
    public const string RoomAllocateFailed = "room.allocate_failed";
    public const string RoomNotFound = "room.not_found";
    public const string RoomFull = "room.full";
    public const string RoomStarted = "room.started";
    public const string RoomNoMatchToRejoin = "room.no_match_to_rejoin";
    public const string ServerLoginFailed = "server.login_failed";
}
