using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using NativeWebSocket;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// The table is server-authoritative. Only one command may be in flight.
// A socket revision is a hint to fetch state, never a second move.
public sealed class DominoSession : IDisposable
{
    readonly HttpClient http;
    public bool Secure => endpoint.StartsWith("https://",StringComparison.OrdinalIgnoreCase);
    readonly string key, user, endpoint;
    readonly Action<JObject> receive;
    readonly Action<string> failed;
    WebSocket socket;
    bool disposed, expired;
    public bool Recovering {get;private set;}
    float reconnectAt, pollAt;
    int notified = -1;
    public int Revision { get; private set; } = -1;
    public string Id { get; private set; }
    public bool Busy { get; private set; }
    public bool Live { get; private set; }
    public int Notifications { get; private set; }

    public static string Option(string flag)
    {
        var args=Environment.GetCommandLineArgs();
        int index=Array.IndexOf(args,flag);
        return index>=0 && index+1<args.Length ? args[index+1] : "";
    }

    public DominoSession(string url, Action<JObject> receive, Action<string> failed)
    {
        string original=url.TrimEnd('/').Replace("://localhost:","://127.0.0.1:");
        if (int.TryParse(Option("-dominoPort"),out int port) && new Uri(url).IsLoopback)
            url=new UriBuilder(url){Port=port}.Uri.ToString();
        endpoint = url.TrimEnd('/').Replace("://localhost:","://127.0.0.1:");
        this.receive = receive;
        this.failed = failed;
        key = "Cutthroat."+original;
        if (Option("-dominoProfile")!="") key+="."+Option("-dominoProfile");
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
        if (Secure)
        {
            var token=PlayerPrefs.GetString(key+".install","");
            if (string.IsNullOrEmpty(token))
            {
                var bytes=new byte[32];
                using (var rng=System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(bytes);
                token=BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
                PlayerPrefs.SetString(key+".install",token);
                PlayerPrefs.Save();
            }
            using (var hash=System.Security.Cryptography.SHA256.Create())
                user="mobile-"+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(token))).Replace("-","").ToLowerInvariant();
            http.DefaultRequestHeaders.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
        }
        http.DefaultRequestHeaders.Add("X-User-Id",user);
    }

    public void Tick()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        socket?.DispatchMessageQueue();
#endif
        if (disposed || Busy) return;
        if (Recovering) { if(Time.unscaledTime>=pollAt) Refresh(); return; }
        if (Revision<0) return;
        if (socket==null && Time.unscaledTime>=reconnectAt) Connect();
        if (notified>Revision || Time.unscaledTime>=pollAt) Request();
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

    public async void Request(string action=null, Domino tile=null, bool left=false, string room=null, int seconds=86400)
    {
        if (disposed || Busy) return;
        Busy = true;
        Recovering=false;
        try
        {
            bool host=action=="host", join=action=="join", start=action=="start";
            bool create = host || join || action=="new" || string.IsNullOrEmpty(Id);
            string path = host ? "games" : join ? "games/"+room+"/join" : start ? "games/"+Id+"/start" : create ? "practice" : "games/"+Id+(action==null ? "" : "/move");
            var data = new JObject { ["mode"]="cutthroat",["turnSeconds"]=seconds,["displayName"]="P"+user.Substring(user.Length-5),["revision"]=Revision, ["action"]=action,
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
                        throw new InvalidOperationException(join ? "Check your room code. The room may already be full or started." :
                            start ? "Only the host can start with four players." : "Refresh to check the latest turn.");
                    var state = JObject.Parse(await response.Content.ReadAsStringAsync());
                    if (disposed) return;
                    int revision = (int)state["__v"];
                    if (create || Revision!=revision || (string)state["status"]=="expired" && !expired)
                    {
                        expired=(string)state["status"]=="expired";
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
                Recovering=ex is HttpRequestException || ex is TaskCanceledException;
                if(Recovering) {Disconnect();notified=-1;}
                Debug.LogWarning("Table request: "+ex.GetBaseException().Message);
                failed(ex is InvalidOperationException ? ex.Message : "Cannot reach the game server.");
            }
        }
        finally
        {
            Busy = false;
            if (!disposed) pollAt = Time.unscaledTime+(Live ? 15 : 5);
        }
    }

    public async Task<JObject> Finishers(string action=null,int id=0)
    {
        using (var req=new HttpRequestMessage(action==null ? HttpMethod.Get : HttpMethod.Post,
            endpoint+"/api/finishers"))
        {
            if (action!=null)
                req.Content=new StringContent(new JObject {["action"]=action,["id"]=id}.ToString(),
                    Encoding.UTF8,"application/json");
            using (var response=await http.SendAsync(req))
            {
                response.EnsureSuccessStatusCode();
                return JObject.Parse(await response.Content.ReadAsStringAsync());
            }
        }
    }

    public async Task<bool> Redeem(string store,string proof)
    {
        if (!Secure || disposed) return false;
        using (var data=new StringContent(new JObject {["store"]=store,["proof"]=proof}.ToString(),
            Encoding.UTF8,"application/json"))
        using (var response=await http.PostAsync(endpoint+"/api/finishers/redeem",data))
        {
            response.EnsureSuccessStatusCode();
            return (bool)JObject.Parse(await response.Content.ReadAsStringAsync())["verified"];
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
