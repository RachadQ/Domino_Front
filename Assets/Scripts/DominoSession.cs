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
    public string LegalUrl(string path) => endpoint+path;
    readonly string endpoint;
    string key, user, authToken, lastStyles;
    public string DisplayName {get; private set;}
    public JArray Recaps {get; private set;}=new JArray();
    public int Avatar => Mathf.Clamp(PlayerPrefs.GetInt(key+".avatar"),0,3);
    public bool HighlightMoves => PlayerPrefs.GetInt(key+".highlightMoves",1)!=0;
    public void ToggleHighlights() => SavePreference(".highlightMoves",HighlightMoves?0:1);
    public bool ShowFinishers => PlayerPrefs.GetInt(key+".finishers",1)!=0;
    public bool DailyReminders => PlayerPrefs.GetInt(key+".reminders",1)!=0;
    public bool SoundEnabled => PlayerPrefs.GetInt(key+".sound",1)!=0;

    void SavePreference(string suffix,int value)
    {
        PlayerPrefs.SetInt(key+suffix,value);
        PlayerPrefs.Save();
        if(SignedIn && !disposed) _ = PushPreferences();
    }

    void ApplyCloudPreferences(JObject prefs)
    {
        if(prefs==null)return;
        if(prefs["avatar"]!=null) PlayerPrefs.SetInt(key+".avatar",Mathf.Clamp((int)prefs["avatar"],0,3));
        if(prefs["highlightMoves"]!=null) PlayerPrefs.SetInt(key+".highlightMoves",(bool)prefs["highlightMoves"]?1:0);
        if(prefs["showFinishers"]!=null) PlayerPrefs.SetInt(key+".finishers",(bool)prefs["showFinishers"]?1:0);
        if(prefs["dailyReminders"]!=null) PlayerPrefs.SetInt(key+".reminders",(bool)prefs["dailyReminders"]?1:0);
        if(prefs["soundEnabled"]!=null) PlayerPrefs.SetInt(key+".sound",(bool)prefs["soundEnabled"]?1:0);
        PlayerPrefs.Save();
    }

    async Task PushPreferences()
    {
        try{
            var payload=new JObject{
                ["avatar"]=Avatar,
                ["highlightMoves"]=HighlightMoves,
                ["showFinishers"]=ShowFinishers,
                ["dailyReminders"]=DailyReminders,
                ["soundEnabled"]=SoundEnabled
            };
            using(var body=new StringContent(payload.ToString(Formatting.None),Encoding.UTF8,"application/json"))
            using(var _=await http.PostAsync(endpoint+"/api/auth/preferences",body)){}
        }catch(Exception){}
    }

    public void ChooseAvatar(int index) => SavePreference(".avatar",Mathf.Clamp(index,0,3));
    public void ToggleFinishers() => SavePreference(".finishers",ShowFinishers?0:1);
    public void ToggleReminders() => SavePreference(".reminders",DailyReminders?0:1);
    public void ToggleSound() => SavePreference(".sound",SoundEnabled?0:1);

    bool checkedDaily;
    public bool ShouldShowDaily(long resetAt,bool claimed)
    {
        if(!SignedIn || checkedDaily)return false;
        checkedDaily=true;
        string pref=key+".dailyPopup";
        string period=resetAt.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if(!DailyReminders || claimed || PlayerPrefs.GetString(pref)==period)return false;
        PlayerPrefs.SetString(pref,period);
        PlayerPrefs.Save();
        return true;
    }

    public bool SignedIn => authToken!=null;
    public bool Expired {get;private set;}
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
        // Keep local guest progress when the development service changes ports.
        key = "Cutthroat."+(original=="http://127.0.0.1:3022" ? "http://127.0.0.1:3001" : original);
        if (Option("-dominoProfile")!="") key+="."+Option("-dominoProfile");
        user = PlayerPrefs.GetString(key+".player","");
        if (string.IsNullOrEmpty(user))
        {
            user = "unity-"+Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(key+".player",user);
            PlayerPrefs.Save();
        }
        Id = PlayerPrefs.GetString(key+".game","");
        http = new HttpClient(new HttpClientHandler { AllowAutoRedirect=false, UseProxy = !new Uri(endpoint).IsLoopback });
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

    public async Task SignIn(bool register,string email,string password,string displayName)
    {
        if (!Secure && !new Uri(endpoint).IsLoopback) throw new InvalidOperationException("Sign-in requires HTTPS.");
        var route=register?"register":"login";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var target=new Uri(endpoint);
        Debug.Log($"[Domino Auth] POST {target.Scheme}://{target.Host}:{target.Port}/api/auth/{route}");
#endif
        var credentials=new JObject { ["email"]=email,["password"]=password,["displayName"]=displayName };
        using(var form=new StringContent(credentials.ToString(Formatting.None),Encoding.UTF8,"application/json"))
        using(var res=await http.PostAsync(endpoint+"/api/auth/"+route,form))
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Domino Auth] {route} HTTP {(int)res.StatusCode} ({res.StatusCode})");
#endif
            if(disposed) return;
            var result=JObject.Parse(await res.Content.ReadAsStringAsync());
            if(!res.IsSuccessStatusCode) throw new InvalidOperationException((string)result["error"]??"Sign-in failed");
            if(register && (int)res.StatusCode==202)return;
            if(string.IsNullOrEmpty((string)result["token"]))throw new InvalidOperationException("Sign in again.");
            authToken=(string)result["token"];
            user=(string)result["player"]["id"];
            Recaps=result["recaps"] as JArray??new JArray();
            DisplayName=(string)result["player"]["displayName"];
            key+="."+user;
            ApplyCloudPreferences(result["player"]["preferences"] as JObject);
            Id=(string)result["gameId"]??"";
            http.DefaultRequestHeaders.Remove("X-User-Id");
            http.DefaultRequestHeaders.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",authToken);
        }
    }

    public async Task<string> RequestEmail(string address,bool reset)
    {
        if(!Secure && !new Uri(endpoint).IsLoopback) throw new InvalidOperationException("Email requests require HTTPS.");
        var data=new JObject {["email"]=address};
        var route=reset?"forgot-password":"resend-verification";
        using(var body=new StringContent(data.ToString(Formatting.None),Encoding.UTF8,"application/json"))
        using(var response=await http.PostAsync(endpoint+"/api/auth/"+route,body))
        {
            var result=JObject.Parse(await response.Content.ReadAsStringAsync());
            if(!response.IsSuccessStatusCode)throw new InvalidOperationException((string)result["error"]);
            return (string)result["message"];
        }
    }

    public async Task<bool> MarkSeen(JObject snapshot)
    {
        try{
            var data=new JObject{["through"]=(int)snapshot["through"]};
            using(var body=new StringContent(data.ToString(),Encoding.UTF8,"application/json"))
            using(var reply=await http.PostAsync(endpoint+"/api/games/"+(string)snapshot["gameId"]+"/seen",body))
                return reply.IsSuccessStatusCode;
        }
        catch(Exception){return false;}
    }

    public async Task<JObject> ProfileStats()
    {
        using(var response=await http.GetAsync(endpoint+"/api/stats")){
            response.EnsureSuccessStatusCode();
            return JObject.Parse(await response.Content.ReadAsStringAsync());
        }
    }

    public async Task<JObject> Friends(string action,string code,string room)
    {
        if(!SignedIn)throw new InvalidOperationException("Sign in to use Friends.");
        using(var req=new HttpRequestMessage(action==null?HttpMethod.Get:HttpMethod.Post,endpoint+"/api/friends")){
            if(action!=null)req.Content=new StringContent(new JObject{
                ["action"]=action,["code"]=code,["room"]=room
            }.ToString(Formatting.None),Encoding.UTF8,"application/json");
            using(var res=await http.SendAsync(req)){
                if((int)res.StatusCode==401)throw new InvalidOperationException("Sign in again to use Friends.");
                var state=JObject.Parse(await res.Content.ReadAsStringAsync());
                if(!res.IsSuccessStatusCode)throw new InvalidOperationException((string)state["error"]??"Unable to update friends.");
                return state;
            }
        }
    }

    public async Task Logout()
    {
        if(SignedIn && !Expired)
            using(var res=await http.PostAsync(endpoint+"/api/auth/logout",null))
                if((int)res.StatusCode!=401) res.EnsureSuccessStatusCode();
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
        var current = socket = new WebSocket(uri.ToString(),SignedIn ?
            new System.Collections.Generic.Dictionary<string,string>{{"Authorization","Bearer "+authToken}} : null);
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

    public async Task<bool> CancelQuick()
    {
        if(Busy || disposed)return false;
        Busy=true;
        try{
            using(var reply=await http.PostAsync(endpoint+"/api/games/"+Id+"/cancel-quick",null)){
                if(!reply.IsSuccessStatusCode || disposed)return false;
                Disconnect();
                notified=Revision=-1;
                Id="";
                PlayerPrefs.DeleteKey(key+".game");
                PlayerPrefs.Save();
                return true;
            }
        }catch(HttpRequestException){return false;}
        catch(TaskCanceledException){return false;}
        finally{Busy=false;}
    }

    public async void Request(string action=null, Domino tile=null, bool left=false, string room=null, int seconds=86400,int seats=4)
    {
        if (disposed || Busy) return;
        Busy = true;
        Recovering=false;
        try
        {
            bool host=action=="host", join=action=="join", start=action=="start";
            bool create = action=="quick" || host || join || action=="new" || string.IsNullOrEmpty(Id);
            string path = action=="quick"?"quick":host ? "games" : join ? "games/"+room+"/join" : start ? "games/"+Id+"/start" : create ? "practice" : "games/"+Id+(action==null ? "" : "/move");
            var data = new JObject { ["mode"]="cutthroat",["maxPlayers"]=seats,["turnSeconds"]=seconds,["displayName"]=DisplayName??"P"+user.Substring(user.Length-5),["revision"]=Revision, ["action"]=action,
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
                    if ((int)response.StatusCode==401 && SignedIn) {
                        Expired=true;
                        throw new InvalidOperationException("Sign in again.");
                    }
                    if ((int)response.StatusCode==404 && !create && action==null)
                    {
                        Id = "";
                        PlayerPrefs.DeleteKey(key+".game");
                        throw new InvalidOperationException("Saved table missing. Retry to start a new one.");
                    }
                    if (!response.IsSuccessStatusCode)
                        throw new InvalidOperationException(join ? "Check your room code. The room may already be full or started." :
                            start ? "The host can start once all seats are filled." : "Refresh to check the latest turn.");
                    var state = JObject.Parse(await response.Content.ReadAsStringAsync());
                    if (disposed) return;
                    int revision = (int)state["__v"];
                    string styles="";
                    foreach(var player in state["players"])
                        styles+=player["theme"]+"/"+player["effect"]+"/"+player["character"]+";";
                    bool styleChange=styles!=lastStyles;
                    lastStyles=styles;
                    if (create || Revision!=revision || styleChange || (string)state["status"]=="expired" && !expired)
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

    public async Task<JObject> Finishers(string action=null,int id=0,int[] seats=null,JObject quote=null,int[] character=null)
    {
        using (var req=new HttpRequestMessage(action==null ? HttpMethod.Get : HttpMethod.Post,
            endpoint+"/api/finishers?packs=5"))
        {
            if (action!=null)
                req.Content=new StringContent(new JObject {["action"]=action,["id"]=id,["seatThemes"]=seats==null?null:new JArray(seats),["quote"]=quote,["character"]=character==null?null:new JArray(character)}.ToString(),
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

    public async Task<bool> LeaveRoom()
    {
        if(Busy || disposed || string.IsNullOrEmpty(Id))return false;
        Busy=true;
        try{
            using(var reply=await http.PostAsync(endpoint+"/api/games/"+Id+"/leave",null)){
                if(!reply.IsSuccessStatusCode || disposed)return false;
                Disconnect();
                notified=Revision=-1;
                Id="";
                PlayerPrefs.DeleteKey(key+".game");
                PlayerPrefs.Save();
                return true;
            }
        }catch(HttpRequestException){return false;}
        catch(TaskCanceledException){return false;}
        finally{Busy=false;}
    }

    public void OpenRoom(string room)
    {
        if(disposed || string.IsNullOrEmpty(room))return;
        Disconnect();
        notified=Revision=-1;
        Id=room;
        PlayerPrefs.SetString(key+".game",Id);
        PlayerPrefs.Save();
        Request();
    }

    public async Task<JArray> Inbox()
    {
        using(var response=await http.GetAsync(endpoint+"/api/games-inbox")){
            response.EnsureSuccessStatusCode();
            var data=JObject.Parse(await response.Content.ReadAsStringAsync());
            return data["games"] as JArray ?? new JArray();
        }
    }

    public async Task<bool> ReportChat(string room,string reason)
    {
        if(disposed || string.IsNullOrEmpty(room))return false;
        using(var body=new StringContent(JsonConvert.SerializeObject(new {reason}),Encoding.UTF8,"application/json"))
        using(var response=await http.PostAsync(endpoint+"/api/games/"+room+"/chat/report",body))
            return response.IsSuccessStatusCode;
    }

    public async Task DeleteAccount(string password)
    {
        if(!SignedIn)throw new InvalidOperationException("Sign in first.");
        using(var body=new StringContent(new JObject{["password"]=password}.ToString(Formatting.None),Encoding.UTF8,"application/json"))
        using(var response=await http.PostAsync(endpoint+"/api/auth/delete-account",body)){
            if(response.IsSuccessStatusCode)return;
            var text=await response.Content.ReadAsStringAsync();
            string msg="Could not delete account.";
            try{ msg=(string)JObject.Parse(text)["error"]??msg; }catch(Exception){}
            throw new InvalidOperationException(msg);
        }
    }

    public async Task<bool> RegisterPushToken(string token,string platform)
    {
        if(!SignedIn || disposed || string.IsNullOrEmpty(token))return false;
        try{
            using(var body=new StringContent(new JObject{["token"]=token,["platform"]=platform}.ToString(Formatting.None),Encoding.UTF8,"application/json"))
            using(var response=await http.PostAsync(endpoint+"/api/auth/push-token",body))
                return response.IsSuccessStatusCode;
        }catch(Exception){return false;}
    }

    public async Task<JArray> RoomChat(string room,string text=null)
    {
        string url=endpoint+"/api/games/"+room+"/chat";
        using(var body=text==null?null:new StringContent(JsonConvert.SerializeObject(new {text}),Encoding.UTF8,"application/json"))
        using(var response=body==null?await http.GetAsync(url):await http.PostAsync(url,body)){
            response.EnsureSuccessStatusCode();
            return JArray.Parse(await response.Content.ReadAsStringAsync());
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
