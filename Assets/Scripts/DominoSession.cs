using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using NativeWebSocket;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// The practice table is server-authoritative. Only one command may be in flight.
// A socket revision is a hint to fetch state, never a second move.
public sealed class DominoSession : IDisposable
{
    readonly HttpClient http;
    readonly string key, user, endpoint;
    readonly Action<JObject> receive;
    readonly Action<string> failed;
    WebSocket socket;
    bool disposed;
    float reconnectAt, pollAt;
    int notified = -1;
    public int Revision { get; private set; } = -1;
    public string Id { get; private set; }
    public bool Busy { get; private set; }
    public bool Live { get; private set; }
    public int Notifications { get; private set; }

    public DominoSession(string url, Action<JObject> receive, Action<string> failed)
    {
        endpoint = url.TrimEnd('/').Replace("://localhost:","://127.0.0.1:");
        this.receive = receive;
        this.failed = failed;
        key = "Cutthroat."+endpoint;
        user = PlayerPrefs.GetString(key+".player","");
        if (string.IsNullOrEmpty(user))
        {
            user = "unity-"+Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(key+".player",user);
            PlayerPrefs.Save();
        }
        Id = PlayerPrefs.GetString(key+".game","");
        http = new HttpClient(new HttpClientHandler { UseProxy = !new Uri(endpoint).IsLoopback });
        http.Timeout = TimeSpan.FromSeconds(15);
        http.DefaultRequestHeaders.Add("X-User-Id",user);
    }

    public void Tick()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        socket?.DispatchMessageQueue();
#endif
        if (disposed || Busy || Revision<0) return;
        if (socket==null && Time.unscaledTime>=reconnectAt) Connect();
        if (notified>Revision || (!Live && Time.unscaledTime>=pollAt)) Request();
    }

    async void Connect()
    {
        var uri = new UriBuilder(endpoint);
        uri.Scheme = uri.Scheme=="https" ? "wss" : "ws";
        uri.Query = "gameId="+Id+"&userId="+Uri.EscapeDataString(user);
        var current = socket = new WebSocket(uri.ToString());
        current.OnMessage += bytes => {
            if (current!=socket || disposed) return;
            var notice = JObject.Parse(Encoding.UTF8.GetString(bytes));
            if ((string)notice["gameId"]!=Id) return;
            notified = Math.Max(notified,(int)notice["revision"]);
            Live = true;
            Notifications++;
        };
        try { await current.Connect(); }
        catch (Exception) { /* HTTP polling continues until the next connection. */ }
        finally
        {
            if (current==socket && !disposed)
            {
                socket = null;
                Live = false;
                reconnectAt = Time.unscaledTime+5;
            }
        }
    }

    public async void Request(string action=null, Domino tile=null, bool left=false)
    {
        if (disposed || Busy) return;
        Busy = true;
        try
        {
            bool create = action=="new" || string.IsNullOrEmpty(Id);
            string path = create ? "practice" : "games/"+Id+(action==null ? "" : "/move");
            var data = new JObject { ["revision"]=Revision, ["action"]=action,
                ["tile"]=tile==null ? JValue.CreateNull() : (JToken)new JArray(tile.left,tile.right),
                ["end"]=left ? "left" : "right" };
            using (var req = new HttpRequestMessage(create || action!=null ? HttpMethod.Post : HttpMethod.Get,
                endpoint+"/api/"+path))
            {
                if (req.Method==HttpMethod.Post)
                    req.Content = new StringContent(data.ToString(Formatting.None),Encoding.UTF8,"application/json");
                using (var response = await http.SendAsync(req))
                {
                    if (disposed) return;
                    if ((int)response.StatusCode==404 && !create && action==null)
                    {
                        Id = "";
                        PlayerPrefs.DeleteKey(key+".game");
                        throw new InvalidOperationException("Saved table missing. Retry to start a new one.");
                    }
                    if (!response.IsSuccessStatusCode)
                        throw new InvalidOperationException("Server returned "+(int)response.StatusCode+". Retry to refresh.");
                    var state = JObject.Parse(await response.Content.ReadAsStringAsync());
                    if (disposed) return;
                    int revision = (int)state["__v"];
                    if (create || Revision!=revision)
                    {
                        receive(state);
                        Id = (string)state["_id"];
                        Revision = revision;
                        if (create)
                        {
                            Disconnect();
                            notified = -1;
                            PlayerPrefs.SetString(key+".game",Id);
                            PlayerPrefs.Save();
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            if (!disposed)
            {
                Debug.LogWarning("Table request: "+ex.GetBaseException().Message);
                failed(ex is InvalidOperationException ? ex.Message : "Cannot reach the game server.");
            }
        }
        finally
        {
            Busy = false;
            if (!disposed) pollAt = Time.unscaledTime+5;
        }
    }

    public void Refresh() { Revision = -1; Request(); }

    void Disconnect()
    {
        var old = socket;
        socket = null;
        Live = false;
        if (old==null) return;
        if (old.State==WebSocketState.Open) _ = old.Close();
        else if (old.State==WebSocketState.Connecting) old.CancelConnection();
    }

    public void Dispose()
    {
        disposed = true;
        Disconnect();
        http.Dispose();
    }
}
