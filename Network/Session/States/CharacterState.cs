using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;
using Serilog;

namespace SurvivalsJourneyServer.Network.Session.States;

/// <summary>
/// Sau khi đăng nhập: lấy nhân vật của tài khoản (mỗi tài khoản một nhân vật), tạo nếu chưa có,
/// rồi vào game. Vào game thành công thì chuyển sang <see cref="GameState"/>.
/// "Vào game" ở đây chỉ là sẵn sàng làm việc với dữ liệu bền; vào trận thì client tự dùng Photon.
/// </summary>
public sealed partial class CharacterState(Client client) : IClientState
{
    private int busy;
    public ClientStateId State => ClientStateId.Character;
    private const int MinNameLength = 3;
    private const int MaxNameLength = 20;

    /// <summary>Chữ (kể cả có dấu như tiếng Việt), số và dấu _; các từ cách nhau đúng một dấu cách.</summary>
    [GeneratedRegex(@"^[\p{L}\p{N}_]+(?: [\p{L}\p{N}_]+)*$")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        switch (message.Tag)
        {
            case MessageTag.GetCharacter:
                RunExclusive(GetCharacterAsync);
                break;
            case MessageTag.CreateCharacter:
                var request = message.Reader.MemRead<CreateCharacterRequest>();
                RunExclusive(() => CreateCharacterAsync(request));
                break;
            case MessageTag.EnterGame:
                EnterGame();
                break;
        }
    }

    /// <summary>Mỗi lúc chỉ chạy một request đọc/ghi DB; request đến khi đang bận bị bỏ qua.</summary>
    private void RunExclusive(Func<Task> action)
    {
        if (Interlocked.Exchange(ref busy, 1) == 1)
        {
            return;
        }

        _ = RunAsync();

        async Task RunAsync()
        {
            try
            {
                await action();
            }
            finally
            {
                Volatile.Write(ref busy, 0);
            }
        }
    }

    private async Task GetCharacterAsync()
    {
        try
        {
            var character = client.Character ?? await LoadCharacterAsync();
            client.MemSend(MessageTag.GetCharacter, new CharacterInfo { Character = character });
        }
        catch (Exception e)
        {
            Log.Error(e, "Client {Id} lấy nhân vật thất bại", client.Id);
            client.MemSend(MessageTag.GetCharacter, new CharacterInfo());
        }
    }

    private async Task<Character?> LoadCharacterAsync()
    {
        var userId = client.UserId ?? throw new InvalidOperationException("Chưa đăng nhập");
        // Phiên cũ của tài khoản vừa đóng có thể chưa lưu xong: chờ để không đọc dữ liệu cũ.
        await client.Server.WaitReleaseAsync(userId);

        await using var db = await client.Server.Db.CreateDbContextAsync();
        var character = await db.Characters
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Stats)
            .Include(c => c.Items)
            .Include(c => c.ShopPurchases)
            .FirstOrDefaultAsync(c => c.UserId == userId);
        if (character == null)
        {
            return null;
        }

        client.Server.Items.BindTemplates(character.Items);
        client.AttachCharacter(character);
        return character;
    }

    private async Task CreateCharacterAsync(CreateCharacterRequest? request)
    {
        var result = new CreateCharacterResult();
        try
        {
            // Chuẩn hoá để "Lĩnh" gõ dạng dựng sẵn hay tổ hợp đều ra cùng một tên; nhiều dấu cách liền nhau gộp thành một.
            var name = Whitespace().Replace((request?.Name ?? string.Empty).Normalize(NormalizationForm.FormC).Trim(), " ");
            if (name.Length is < MinNameLength or > MaxNameLength || !NamePattern().IsMatch(name))
            {
                throw new InvalidException(TextKeys.CharacterInvalidName);
            }

            var characterClass = request?.Class ?? default;
            if (!Enum.IsDefined(characterClass))
            {
                throw new InvalidException(TextKeys.CharacterInvalidClass);
            }

            if (client.Character != null || await LoadCharacterAsync() != null)
            {
                throw new InvalidException(TextKeys.CharacterAlreadyExists);
            }

            var character = client.Server.Characters.Create(client.UserId!.Value, name, characterClass);
            await SaveNewAsync(character);
            client.AttachCharacter(character);

            result.Success = true;
            result.Character = character;
            result.Messages = [client.GetText(TextKeys.CharacterCreated)];
            Log.Information("User {UserId} created character {Id} ({Name}, {Class})",
                client.UserId, character.Id, character.Name, character.Class);
        }
        catch (InvalidException e)
        {
            result.Success = false;
            result.Messages = e.GetMessages(client);
        }
        catch (Exception e)
        {
            Log.Error(e, "Client {Id} tạo nhân vật thất bại", client.Id);
            result.Success = false;
            result.Messages = [client.GetText(TextKeys.AuthError)];
        }

        client.MemSend(MessageTag.CreateCharacter, result);
    }

    private async Task SaveNewAsync(Character character)
    {
        await using var db = await client.Server.Db.CreateDbContextAsync();
        if (await db.Characters.AnyAsync(c => c.Name == character.Name))
        {
            throw new InvalidException(TextKeys.CharacterNameTaken);
        }

        db.Characters.Add(character);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai người tạo cùng tên cùng lúc: unique index chặn người sau.
            if (await NameExistsAsync(character.Name))
            {
                throw new InvalidException(TextKeys.CharacterNameTaken);
            }

            throw;
        }
    }

    private async Task<bool> NameExistsAsync(string name)
    {
        await using var db = await client.Server.Db.CreateDbContextAsync();
        return await db.Characters.AnyAsync(c => c.Name == name);
    }

    private void EnterGame()
    {
        var result = new Result();
        // Đang tải hoặc tạo nhân vật thì chưa cho vào.
        if (Volatile.Read(ref busy) == 1 || client.Character is not { } character)
        {
            result.Messages = [client.GetText(TextKeys.CharacterNone)];
            client.MemSend(MessageTag.EnterGame, result);
            return;
        }

        // Đổi state trước khi gửi: message của GameState đến ngay sau kết quả này.
        client.ChangeState(new GameState(client, character));
        result.Success = true;
        client.MemSend(MessageTag.EnterGame, result);
        Log.Information("Character {Id} ({Name}) entered game", character.Id, character.Name);
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
