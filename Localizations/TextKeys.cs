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
}
