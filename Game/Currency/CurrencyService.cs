using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Localizations;

namespace SurvivalsJourneyServer.Game.Currency;

/// <summary>
/// Điểm duy nhất được sửa tiền (vàng, kim cương) của nhân vật. Client không bao giờ gửi số tiền lên:
/// shop, chế tạo, phần thưởng... tự gọi service này sau khi đã kiểm tra hợp lệ.
/// Các method tự lock <see cref="Character.Sync"/>; gọi lồng trong lock đó cũng được.
/// Sau giao dịch quan trọng thì nơi gọi nên <c>PersistenceService.SaveNowAsync</c>.
/// </summary>
public sealed class CurrencyService
{
    public long Get(Character character, CurrencyType currency)
    {
        lock (character.Sync)
        {
            return currency switch
            {
                CurrencyType.Gold => character.Gold,
                CurrencyType.Gem => character.Gem,
                _ => throw new ArgumentOutOfRangeException(nameof(currency), currency, null),
            };
        }
    }

    public bool Has(Character character, CurrencyType currency, long amount) => Get(character, currency) >= amount;

    public void Add(Character character, CurrencyType currency, long amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0)
        {
            return;
        }

        lock (character.Sync)
        {
            Set(character, currency, checked(Get(character, currency) + amount));
        }

        character.Tracking.Core.MarkDirty();
    }

    /// <summary>Trừ tiền, không đủ thì ném <see cref="InvalidException"/> và không trừ gì.</summary>
    public void Spend(Character character, CurrencyType currency, long amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0)
        {
            return;
        }

        lock (character.Sync)
        {
            var balance = Get(character, currency);
            if (balance < amount)
            {
                throw new InvalidException(currency == CurrencyType.Gem
                    ? TextKeys.CurrencyNotEnoughGem
                    : TextKeys.CurrencyNotEnoughGold);
            }

            Set(character, currency, balance - amount);
        }

        character.Tracking.Core.MarkDirty();
    }

    public void AddGold(Character character, long amount) => Add(character, CurrencyType.Gold, amount);

    public bool HasGold(Character character, long amount) => Has(character, CurrencyType.Gold, amount);

    public void SpendGold(Character character, long amount) => Spend(character, CurrencyType.Gold, amount);

    private static void Set(Character character, CurrencyType currency, long value)
    {
        switch (currency)
        {
            case CurrencyType.Gold:
                character.Gold = value;
                break;
            case CurrencyType.Gem:
                character.Gem = value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(currency), currency, null);
        }
    }
}
