using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Loomgram.Telegram;

// This executable is separate from the WinUI app. Never use an existing profile.
var root = Path.Combine(AppContext.BaseDirectory, $"probe-{Guid.NewGuid():N}");
if (args is ["--offline"]) return Probe(0, null);
if (args is not ["--production-probe", var credentialFile])
{
    Console.Error.WriteLine("Expected --production-probe <local DPAPI file>.");
    return 2;
}

try
{
    byte[] data = ProtectedData.Unprotect(File.ReadAllBytes(credentialFile), null, DataProtectionScope.CurrentUser);
    try
    {
        using var config = JsonDocument.Parse(data);
        var credentials = config.RootElement;
        return Probe(credentials.GetProperty("api_id").GetInt32(), credentials.GetProperty("api_hash").GetString());
    }
    finally { CryptographicOperations.ZeroMemory(data); }
}
catch (DllNotFoundException) { Console.Error.WriteLine("TDLib or a native dependency is missing."); }
catch (Exception error) { Console.Error.WriteLine($"Probe failed: {error.GetType().Name}"); }
return 1;

int Probe(int id, string hash)
{
    var client = new TdJsonClient();
    var timer = Stopwatch.StartNew();
    bool configured = false, requested = false;
    try
    {
        while (timer.Elapsed < TimeSpan.FromSeconds(30) && client.Receive())
        {
            if (client.Auth.Error != "")
            {
                Console.Error.WriteLine($"TDLib: {client.Auth.Error}");
                return 1;
            }
            if (!configured && client.Auth.Stage == "parameters")
            {
                if (args is ["--offline"])
                {
                    Console.WriteLine("TDLib requested parameters.");
                    return 0;
                }
                client.Auth.Configure(new TelegramProfile(root), id, hash, "0.0.1-alpha");
                configured = true;
            }
            if (configured && !requested && !client.Auth.Locked && client.Auth.Stage == "phoneEntry")
            {
                client.ProbeNetwork();
                requested = true;
            }
            if (client.Reachable is bool ok)
            {
                Console.WriteLine(ok ? "Telegram responded before login." : "Pre-login request failed.");
                return ok ? 0 : 1;
            }
        }
        Console.Error.WriteLine("No confirmed Telegram response.");
        return 1;
    }
    finally
    {
        if (!client.IsClosed) client.Close();
        timer.Restart();
        while (!client.IsClosed && timer.Elapsed < TimeSpan.FromSeconds(10)) client.Receive();
        if (!client.IsClosed) throw new TimeoutException();
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }
}
