using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Loomgram.Telegram;

// One owner processes requests, replies and updates in td_receive order.
internal sealed class TdAuthorization
{
    private readonly Action<JsonObject> send;
    private long serial;
    private long? pending;
    public string Stage { get; private set; } = "loading";
    public string Error { get; private set; } = "";
    public bool Locked => pending.HasValue;
    public string Token { get; private set; }
    public string Hint { get; private set; }
    public string CodeKind { get; private set; }
    public int? CodeLength { get; private set; }

    internal TdAuthorization(Action<JsonObject> send) => this.send = send;

    public void Apply(JsonObject message)
    {
        string type = (string)message["@type"];
        if (type is "ok" or "error")
        {
            if (!Locked || (long?)message["@extra"] != pending) return;
            pending = null;
            if (type == "error")
                Error = (string)message["message"] switch
                {
                    "API_ID_PUBLISHED_FLOOD" => "publishedApiLimit",
                    "API_ID_INVALID" => "invalidApiId",
                    _ when (int?)message["code"] == 429 => "limitExceeded",
                    "PHONE_NUMBER_INVALID" => "invalidPhoneNumber",
                    "PHONE_NUMBER_BANNED" => "phoneBanned",
                    "PHONE_CODE_INVALID" => "invalidCode",
                    "PHONE_CODE_EXPIRED" => "codeExpired",
                    "PASSWORD_HASH_INVALID" => "invalidPassword",
                    _ => "generic"
                };
            return;
        }
        if (type != "updateAuthorizationState") return;
        var state = message["authorization_state"];
        Token = Hint = CodeKind = null;
        CodeLength = null;
        Error = "";
        Stage = (string)state?["@type"] switch
        {
            "authorizationStateWaitTdlibParameters" => "parameters",
            "authorizationStateWaitPhoneNumber" => "phoneEntry",
            "authorizationStateWaitOtherDeviceConfirmation" => ReadQr((string)state["link"]),
            "authorizationStateWaitCode" => ReadCode(state["code_info"]?["type"]),
            "authorizationStateWaitPassword" => "passwordEntry",
            "authorizationStateReady" => "ready",
            "authorizationStateClosing" or "authorizationStateLoggingOut" => "closing",
            "authorizationStateClosed" => "closed",
            _ => "unsupported"
        };
        if (Stage == "passwordEntry") Hint = (string)state["password_hint"];
        if (Stage is "closed" or "closing" or "ready") pending = null;
    }

    private string ReadQr(string link)
    {
        const string prefix = "tg://login?token=";
        if (link == null || !link.StartsWith(prefix, StringComparison.Ordinal)) return "unsupported";
        string token = link[prefix.Length..];
        if (!Regex.IsMatch(token, @"\A[A-Za-z0-9_-]+={0,2}\z")) return "unsupported";
        Token = token;
        return "displayToken";
    }

    private string ReadCode(JsonNode type)
    {
        CodeKind = (string)type?["@type"] switch
        {
            "authenticationCodeTypeTelegramMessage" => "otherSession",
            "authenticationCodeTypeSms" => "sms",
            _ => null
        };
        if (CodeKind == null) return "unsupported";
        CodeLength = (int?)type["length"];
        return "confirmationCodeEntry";
    }

    public void Configure(TelegramProfile profile, int apiId, string apiHash)
    {
        Require("parameters");
        if (apiId <= 0 || !Regex.IsMatch(apiHash ?? "", @"\A[0-9a-fA-F]{32}\z"))
            throw new ArgumentException("Invalid Telegram application credentials.");
        var version = typeof(TdAuthorization).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
            ?? throw new InvalidOperationException("Missing application version.");
        byte[] key = profile.OpenKey();
        try
        {
            Submit(new JsonObject
            {
                ["@type"] = "setTdlibParameters", ["use_test_dc"] = false,
                ["database_directory"] = profile.Database, ["files_directory"] = profile.Files,
                ["database_encryption_key"] = Convert.ToBase64String(key),
                ["use_file_database"] = true, ["use_chat_info_database"] = true,
                ["use_message_database"] = true, ["use_secret_chats"] = false,
                ["api_id"] = apiId, ["api_hash"] = apiHash, ["system_language_code"] = "ru",
                ["device_model"] = "Loomgram",
                ["system_version"] = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ? "Windows 11" : Environment.OSVersion.VersionString,
                ["application_version"] = version
            });
        }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    public void RequestQr()
    {
        Require("phoneEntry");
        Submit(new JsonObject { ["@type"] = "requestQrCodeAuthentication", ["other_user_ids"] = new JsonArray() });
    }

    public void SendPhone(string number)
    {
        Require("phoneEntry");
        if (!Regex.IsMatch(number ?? "", @"\A\+[1-9][0-9]{1,14}\z"))
            throw new ArgumentException("Expected an international phone number.");
        Submit(new JsonObject { ["@type"] = "setAuthenticationPhoneNumber", ["phone_number"] = number });
    }

    public void SubmitSecret(string step, string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        if (step == "code")
        {
            Require("confirmationCodeEntry");
            Submit(new JsonObject { ["@type"] = "checkAuthenticationCode", ["code"] = value });
        }
        else if (step == "password")
        {
            Require("passwordEntry");
            Submit(new JsonObject { ["@type"] = "checkAuthenticationPassword", ["password"] = value });
        }
        else throw new ArgumentException("Unsupported authentication step.");
    }

    private void Require(string stage)
    {
        if (Locked || Stage != stage) throw new InvalidOperationException("Unexpected authentication step.");
    }

    private void Submit(JsonObject request)
    {
        Error = "";
        request["@extra"] = ++serial;
        pending = serial;
        try { send(request); }
        catch { pending = null; throw; }
    }
}
