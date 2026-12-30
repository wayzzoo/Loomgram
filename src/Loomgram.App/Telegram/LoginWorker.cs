using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;

namespace Loomgram.Telegram;

// The only receiver for this process. No chat updates are forwarded during login.
internal sealed class LoginWorker(string credentialFile, Action<LoginState> publish, Action<ChatSnapshot> display)
{
    private readonly ConcurrentQueue<Action<ChatStore>> commands = new();
    internal event Action<int> FileCompleted;
    public void OpenFolder(int id) => commands.Enqueue(store => store.SelectFolder(id));
    public void NextPage(int id) => commands.Enqueue(store => store.NextPage(id));
    public void OpenChat(long id) => commands.Enqueue(store => store.SelectChat(id));
    public void SelectMessage(long chat, long message) =>
        commands.Enqueue(store => store.SelectMessage(chat, message));
    public void SidebarTab(string tab) => commands.Enqueue(store =>
    {
        store.ShowContacts(tab == "contacts");
        store.ShowCalls(tab == "calls");
    });
    public void MoreCalls() => commands.Enqueue(store => store.MoreCalls());
    public void ResolveContact(long id) => commands.Enqueue(store => store.ResolveContact(id));
    public void Search(string text) => commands.Enqueue(store => store.Search(text));
    public void Older(long id, long oldest) => commands.Enqueue(store => store.Older(id, oldest));
    public void Viewed(long id, long last) => commands.Enqueue(store => store.Viewed(id, last));
    public void SendText(long id, string body, long reply, Action<bool> done) =>
        commands.Enqueue(store => store.SendText(id, body, reply, done));
    public void SendAttachment(long id, string body, long reply, string kind, string path, int width, int height, Action<bool> done, OutgoingPhoto upload = null) =>
        commands.Enqueue(store => store.SendAttachment(id, body, reply, kind, path, done, width, height, upload));
    public void DownloadPhoto(int file, Action<string> done) =>
        commands.Enqueue(store => store.DownloadPhoto(file, done));

    public void DownloadWallpaper(long chatId, int file, Action<string> done) =>
        commands.Enqueue(store => store.DownloadWallpaper(chatId, file, done));

    public void DownloadPlayback(long chatId, long messageId, PlaybackInfo expected, Action<string> done) =>
        commands.Enqueue(store => store.DownloadPlayback(chatId, messageId, expected, done));
    private volatile bool stopping;
    private string password;

    public void Start() => new Thread(Run) { Name = "TDLib login" }.Start();
    public void Stop() => stopping = true;
    public void Submit(string value) => Interlocked.CompareExchange(ref password, value, null);

    private void Configure(TdAuthorization auth, TelegramProfile profile)
    {
        var bytes = ProtectedData.Unprotect(File.ReadAllBytes(credentialFile), null, DataProtectionScope.CurrentUser);
        try
        {
            using var document = JsonDocument.Parse(bytes);
            var config = document.RootElement;
            int id = config.GetProperty("api_id").GetInt32();
            if (id == 17349) throw new InvalidDataException("A project API ID is required.");
            auth.Configure(profile, id, config.GetProperty("api_hash").GetString());
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    private void Run()
    {
        try
        {
            var profile = new TelegramProfile();
            var directory = Path.GetDirectoryName(profile.Database);
            Directory.CreateDirectory(directory);
            using var lease = new FileStream(Path.Combine(directory, "login.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var client = new TdJsonClient();
            try { Pump(client, profile); }
            finally
            {
                Interlocked.Exchange(ref password, null);
                if (!client.IsClosed) client.Close();
                var elapsed = Stopwatch.StartNew();
                while (!client.IsClosed && elapsed.Elapsed < TimeSpan.FromSeconds(15)) client.Receive();
                if (!client.IsClosed) throw new TimeoutException();
            }
        }
        catch (Exception)
        {
            if (!stopping) publish(new LoginState("failed"));
        }
    }

    private void Pump(TdJsonClient client, TelegramProfile profile)
    {
        var auth = client.Auth;
        bool configured = false, requested = false, ready = false;
        LoginState previous = null;
        var refresh = Stopwatch.StartNew();
        var startup = Stopwatch.StartNew();
        while (!stopping && client.Receive())
        {
            if (stopping) return;
            if (auth.Stage == "ready")
            {
                if (!ready)
                {
                    ready = true;
                    client.Chats.FileCompleted = id => FileCompleted?.Invoke(id);
                    client.Chats.Start();
                    publish(new LoginState("ready"));
                }
                while (commands.TryDequeue(out var command)) command(client.Chats);
                client.Chats.Tick();
                if (client.Chats.Dirty && refresh.ElapsedMilliseconds >= 100)
                {
                    display(client.Chats.Snapshot());
                    refresh.Restart();
                }
                continue;
            }
            if (ready) throw new InvalidOperationException("Authorization ended.");
            if (auth.Error != "" && auth.Stage != "passwordEntry")
                throw new InvalidOperationException("TDLib rejected initialization.");
            if (!configured && auth.Stage == "parameters")
            {
                Configure(auth, profile);
                configured = true;
            }
            if (auth.Stage == "phoneEntry" && !auth.Locked && !requested)
            {
                client.Auth.RequestQr();
                requested = true;
            }
            if (auth.Stage is "loading" or "parameters" or "phoneEntry")
            {
                if (startup.Elapsed > TimeSpan.FromSeconds(60)) throw new TimeoutException();
                continue;
            }
            if (auth.Stage == "passwordEntry" && !auth.Locked &&
                Interlocked.Exchange(ref password, null) is string value)
                auth.SubmitSecret("password", value);

            var state = new LoginState(auth.Stage, auth.Token, auth.Hint, auth.Error, auth.Locked);
            if (state != previous) publish(state);
            previous = state;
            if (auth.Stage is not ("displayToken" or "passwordEntry")) return;
        }
        if (!stopping) publish(new LoginState("failed"));
    }

}

internal sealed record LoginState(string Stage, string Token = null, string Hint = null, string Error = "", bool Locked = false)
{
    public override string ToString() => Stage;
}
