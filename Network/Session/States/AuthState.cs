using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;
using SurvivalsJourneyServer.Security;
using Serilog;

namespace SurvivalsJourneyServer.Network.Session.States;

/// <summary>
/// State đầu tiên sau handshake: đăng nhập hoặc đăng ký (đăng ký xong là đăng nhập luôn).
/// Thành công thì chuyển sang <see cref="CharacterState"/>.
/// Dedicated Server cũng kết nối như client thường rồi gửi MessageTag.ServerLogin để sang <see cref="GameServerState"/>.
/// </summary>
public sealed partial class AuthState(Client client) : IClientState
{
    private const int MinPasswordLength = 6;
    private const int MaxPasswordLength = 64;
    private int busy;
    public ClientStateId State => ClientStateId.Auth;
    [GeneratedRegex("^[a-z0-9_]{4,20}$")]
    private static partial Regex UsernamePattern();

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        if (message.Tag == MessageTag.ServerLogin)
        {
            ServerLogin(message.Reader.MemRead<ServerLoginRequest>());
            return;
        }

        if (message.Tag is not (MessageTag.Login or MessageTag.Register))
        {
            return;
        }

        var tag = message.Tag;
        var request = message.Reader.MemRead<AuthRequest>();
        if (Interlocked.Exchange(ref busy, 1) == 1)
        {
            // Request trước chưa xong: bỏ qua, client sẽ nhận kết quả của request trước.
            return;
        }

        _ = HandleAsync(tag, request);
    }

    private async Task HandleAsync(MessageTag tag, AuthRequest? request)
    {
        var result = new AuthResult();
        try
        {
            var username = request?.Username.Trim().ToLowerInvariant() ?? string.Empty;
            var password = request?.Password ?? string.Empty;
            if (!UsernamePattern().IsMatch(username))
            {
                throw new InvalidException(TextKeys.AuthInvalidUsername);
            }

            if (password.Length is < MinPasswordLength or > MaxPasswordLength)
            {
                throw new InvalidException(TextKeys.AuthInvalidPassword, MinPasswordLength, MaxPasswordLength);
            }

            var account = tag == MessageTag.Register
                ? await RegisterAsync(username, password)
                : await LoginAsync(username, password);

            if (!client.Server.TryBindUser(client, account.UserId))
            {
                throw new InvalidException(TextKeys.AuthAlreadyOnline);
            }

            result.Success = true;
            result.UserId = account.UserId;
            result.Username = account.Username;
            result.Messages = [client.GetText(tag == MessageTag.Register ? TextKeys.AuthRegisterSuccess : TextKeys.AuthLoginSuccess)];
            Log.Information("Client {Id} {Action} as user {UserId} ({Username})",
                client.Id, tag == MessageTag.Register ? "registered" : "logged in", account.UserId, account.Username);
        }
        catch (InvalidException e)
        {
            result.Success = false;
            result.Messages = e.GetMessages(client);
        }
        catch (Exception e)
        {
            Log.Error(e, "Client {Id} {Tag} thất bại", client.Id, tag);
            result.Success = false;
            result.Messages = [client.GetText(TextKeys.AuthError)];
        }
        finally
        {
            Volatile.Write(ref busy, 0);
        }

        // Trả về cùng tag với request để client dùng được Request/MemRequestWait.
        client.MemSend(tag, result);
        if (result.Success)
        {
            client.ChangeState(new CharacterState(client));
        }
    }

    private void ServerLogin(ServerLoginRequest? request)
    {
        if (Volatile.Read(ref busy) == 1)
        {
            return;
        }

        var result = new ServerLoginResult();
        if (!client.Server.Matches.CheckSecret(request?.Secret))
        {
            Log.Warning("Client {Id} server login rejected", client.Id);
            result.Messages = [client.GetText(TextKeys.ServerLoginFailed)];
            client.MemSend(MessageTag.ServerLogin, result);
            return;
        }

        var server = client.Server.Matches.RegisterServer(client, request!.Name);
        // Đổi state trước khi gửi: AssignMatch có thể đến ngay sau kết quả này.
        client.ChangeState(new GameServerState(client, server));
        result.Success = true;
        result.ServerId = server.Id;
        client.MemSend(MessageTag.ServerLogin, result);
    }

    private async Task<LocalAccount> LoginAsync(string username, string password)
    {
        await using var db = await client.Server.Db.CreateDbContextAsync();
        var account = await db.LocalAccounts
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Username == username);
        // Sai tên hay sai mật khẩu đều báo chung một câu.
        if (account == null || !PasswordHasher.Verify(password, account.PasswordHash))
        {
            throw new InvalidException(TextKeys.AuthWrongCredentials);
        }

        account.User.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return account;
    }

    /// <summary>Tạo User và LocalAccount trong cùng một lần lưu.</summary>
    private async Task<LocalAccount> RegisterAsync(string username, string password)
    {
        await using var db = await client.Server.Db.CreateDbContextAsync();
        if (await db.LocalAccounts.AnyAsync(a => a.Username == username))
        {
            throw new InvalidException(TextKeys.AuthUsernameTaken);
        }

        var now = DateTime.UtcNow;
        var account = new LocalAccount
        {
            User = new User
            {
                CreatedAt = now,
                LastLoginAt = now,
            },
            Username = username,
            PasswordHash = PasswordHasher.Hash(password),
        };
        db.LocalAccounts.Add(account);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai người đăng ký cùng tên cùng lúc: unique index chặn người sau.
            if (await UsernameExistsAsync(username))
            {
                throw new InvalidException(TextKeys.AuthUsernameTaken);
            }

            throw;
        }

        return account;
    }

    private async Task<bool> UsernameExistsAsync(string username)
    {
        await using var db = await client.Server.Db.CreateDbContextAsync();
        return await db.LocalAccounts.AnyAsync(a => a.Username == username);
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
