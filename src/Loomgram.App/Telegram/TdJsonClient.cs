using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Threading;

namespace Loomgram.Telegram;

// td_receive is process-wide. Keep one client on a dedicated worker until Closed.
internal sealed class TdJsonClient
{
    private static int active;
    private readonly int id;
    private readonly int owner = Environment.CurrentManagedThreadId;
    private bool closing;
    private bool closed;
    public TdAuthorization Auth { get; }
    public ChatStore Chats { get; }
    public bool IsClosed => closed;

#if TD_PROBE
    internal bool? Reachable { get; private set; }

    internal void ProbeNetwork()
    {
        if (Auth.Stage != "phoneEntry") throw new InvalidOperationException();
        Send(new JsonObject { ["@type"] = "getCountryCode", ["@extra"] = -1 });
    }
#endif

    private const string Library = "tdjson.dll";
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int td_create_client_id();
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void td_send(int client, [MarshalAs(UnmanagedType.LPUTF8Str)] string json);
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern nint td_receive(double timeout);
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern nint td_execute([MarshalAs(UnmanagedType.LPUTF8Str)] string json);

    public TdJsonClient()
    {
        if (Interlocked.CompareExchange(ref active, 1, 0) != 0)
            throw new InvalidOperationException("TDLib already has a receiver.");
        try
        {
            var result = Read(td_execute("""{"@type":"setLogStream","log_stream":{"@type":"logStreamEmpty"}}"""));
            if ((string)result?["@type"] != "ok") throw new InvalidOperationException("Cannot disable TDLib logging.");
            Auth = new TdAuthorization(Send);
            Chats = new ChatStore(Send);
            id = td_create_client_id();
            td_send(id, """{"@type":"getOption","name":"version"}""");
        }
        catch { Interlocked.Exchange(ref active, 0); throw; }
    }

    private static JsonObject Read(nint ptr)
    {
        if (ptr == 0) return null;
        try { return JsonNode.Parse(Marshal.PtrToStringUTF8(ptr)).AsObject(); }
        catch (System.Text.Json.JsonException) { throw new InvalidDataException("Malformed TDLib response."); }
    }

    private void CheckOwner()
    {
        if (owner != Environment.CurrentManagedThreadId || closed)
            throw new InvalidOperationException("TDLib receiver unavailable on this thread.");
    }

    private void Send(JsonObject request)
    {
        CheckOwner();
        if (closing) throw new InvalidOperationException("TDLib is closing.");
        td_send(id, request.ToJsonString());
    }

    // Continue receiving after Close until this returns false.
    public bool Receive()
    {
        CheckOwner();
        var message = Read(td_receive(0.1));
        if ((int?)message?["@client_id"] != id) return true;
#if TD_PROBE
        if ((long?)message["@extra"] == -1)
        {
            Reachable = (string)message["@type"] == "text";
            return true;
        }
#endif
        Auth.Apply(message);
        if (!closing) Chats.Apply(message);
        if (Auth.Stage != "closed") return true;
        closed = true;
        Interlocked.Exchange(ref active, 0);
        return false;
    }

    public void Close()
    {
        CheckOwner();
        if (closing) return;
        closing = true;
        td_send(id, """{"@type":"close"}""");
    }
}
