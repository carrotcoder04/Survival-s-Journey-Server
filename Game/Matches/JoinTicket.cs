using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Game.Matches;

/// <summary>
/// Vé vào phòng ký HMAC-SHA256, Dedicated Server kiểm tra trong OnConnectRequest của Fusion
/// (ServerConnectionTicketValidator bên Unity, phải khớp định dạng).
/// Layout: version(1) keyIndex(1) expires(4, BE) nonce(8) userLen(1) user nameLen(1) name class(1) mac(16).
/// Mã phòng và MatchId không nằm trong vé mà được trộn vào MAC, nên vé chỉ dùng được đúng phòng đó.
/// Vé đi trong connection token của Fusion (tối đa 128 byte sau base64url), nên tên bị cắt còn 48 byte.
/// </summary>
public static class JoinTicket
{
    public const byte Version = 3;
    private const int MacBytes = 16;
    private const int MaxNameBytes = 48;

    public static string Create(Match match, int characterId, string name, CharacterClass characterClass, int lifetimeSeconds)
    {
        var user = Encoding.UTF8.GetBytes(characterId.ToString());
        var nameBytes = TruncateUtf8(name, MaxNameBytes);
        var expires = (uint)DateTimeOffset.UtcNow.AddSeconds(lifetimeSeconds).ToUnixTimeSeconds();

        var body = new byte[14 + 1 + user.Length + 1 + nameBytes.Length + 1];
        body[0] = Version;
        body[1] = 0;
        BinaryPrimitives.WriteUInt32BigEndian(body.AsSpan(2, 4), expires);
        RandomNumberGenerator.Fill(body.AsSpan(6, 8));
        var cursor = 14;
        body[cursor++] = (byte)user.Length;
        user.CopyTo(body, cursor);
        cursor += user.Length;
        body[cursor++] = (byte)nameBytes.Length;
        nameBytes.CopyTo(body, cursor);
        cursor += nameBytes.Length;
        body[cursor] = (byte)characterClass;

        var signed = new List<byte>(body.Length + 64);
        signed.AddRange(body);
        signed.Add(0);
        signed.AddRange(Encoding.UTF8.GetBytes(match.Code));
        signed.Add(0);
        signed.AddRange(Encoding.UTF8.GetBytes(match.Id));
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(match.TicketSecret), signed.ToArray());

        var ticket = new byte[body.Length + MacBytes];
        body.CopyTo(ticket, 0);
        Array.Copy(mac, 0, ticket, body.Length, MacBytes);
        return Convert.ToBase64String(ticket).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>Cắt chuỗi theo số byte UTF-8 mà không cắt đôi một ký tự.</summary>
    private static byte[] TruncateUtf8(string value, int maxBytes)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        if (bytes.Length <= maxBytes)
        {
            return bytes;
        }

        var length = maxBytes;
        // Lùi về đầu một ký tự (byte không có dạng 10xxxxxx).
        while (length > 0 && (bytes[length] & 0xC0) == 0x80)
        {
            length--;
        }

        return bytes[..length];
    }
}
