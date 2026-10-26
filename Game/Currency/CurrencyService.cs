using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Localizations;

namespace SurvivalsJourneyServer.Game.Currency;

/// <summary>
/// Điểm duy nhất được sửa tiền của nhân vật. Client không bao giờ gửi số tiền lên:
/// shop, chế tạo, phần thưởng... tự gọi service này sau khi đã kiểm tra hợp lệ.
/// Các method tự lock <see cref="Character.Sync"/>; gọi lồng trong lock đó cũng được.
/// Sau giao dịch quan trọng thì nơi gọi nên <c>PersistenceService.SaveNowAsync</c>.
/// </summary>
public sealed class CurrencyService
{
    public void AddGold(Character character, long amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0)
        {
            return;
        }

        lock (character.Sync)
        {
            character.Gold = checked(character.Gold + amount);
        }

        character.Tracking.Core.MarkDirty();
    }

    public bool HasGold(Character character, long amount)
    {
        lock (character.Sync)
        {
            return character.Gold >= amount;
        }
    }

    /// <summary>Trừ tiền, không đủ thì ném <see cref="InvalidException"/> và không trừ gì.</summary>
    public void SpendGold(Character character, long amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0)
        {
            return;
        }

        lock (character.Sync)
        {
            if (character.Gold < amount)
            {
                throw new InvalidException(TextKeys.CurrencyNotEnoughGold);
            }

            character.Gold -= amount;
        }

        character.Tracking.Core.MarkDirty();
    }
}
