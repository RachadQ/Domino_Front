using UnityEngine;
using TMPro;
using Image = UnityEngine.UI.Image;
using Button = UnityEngine.UI.Button;

public sealed partial class LocalDominoTable : MonoBehaviour
{
    readonly string[] Names = {"You","Maya","Leo","Jules"};
    static readonly Color Dark = new Color32(8,36,41,255);
    static readonly Color Gold = new Color32(255,206,111,255);
    static readonly Color Paper = new Color32(254,248,227,255);
    static readonly Color Mint = new Color32(165,209,196,255);
    static readonly Color Shade = new Color(0,0,0,.28f);

    public CutthroatMatch Game { get; private set; }
    RectTransform canvas, root;
    DominoArt art;
    Domino selected;
    float nextMove, w, h;
    Vector2 lastSize;
    string recent = "";

    const string ThemeKey = "Cutthroat.SeatThemes.v1";
    readonly int[] themes = {0,1,2,3};
    int editing = -1, previewTheme = -1;
    int[] unlocked={0,1,2,3,4}, themePrices=new int[DominoArt.Titles.Length];
    readonly int[] seatEffects=new int[4], practiceSeats={0,1,2,3};
    int? roundPaid,winPaid;
    Newtonsoft.Json.Linq.JArray sets,effects;
    bool Visible(Newtonsoft.Json.Linq.JArray entries,int id)=>Session==null || entries!=null && id<entries.Count && (bool)entries[id]["enabled"];
    int Owner(int id)=>multiplayer ? (themes[0]==id?0:-1) : System.Array.IndexOf(themes,id);
    bool Owns(int id) => System.Array.IndexOf(unlocked,id)>=0;

    void LoadThemes()
    {
        string saved = PlayerPrefs.GetString(ThemeKey,"");
        if (saved.Length != themes.Length) return;
        for (int i=0;i<saved.Length;i++)
            if (saved[i]<'0' || !Owns(saved[i]-'0') || saved.IndexOf(saved[i])!=i) return;
        for (int i=0;i<themes.Length;i++) themes[i]=saved[i]-'0';
    }

    void Assign(int theme)
    {
        if (!Owns(theme))
        {
            previewTheme=theme;
            notice=null;
            Draw();
            return;
        }
        int other = Owner(theme);
        if (other>=0) themes[other]=themes[editing];
        themes[editing]=theme;
        if(Session!=null) {
            if(multiplayer) practiceSeats[0]=theme;
            else themes.CopyTo(practiceSeats,0);
            Wallet("themes");
        }
        Draw();
    }

    void Resume()
    {
        if (previewTheme>=0) { previewTheme=-1; confirm=-1; notice=null; Draw(); return; }
        if(loading)return;
        if(Session==null){ PlayerPrefs.SetString(ThemeKey,string.Concat(themes)); PlayerPrefs.Save(); }
        editing=-1;
        nextMove=Time.unscaledTime+1;
        Draw();
    }

    void ThemeMenu()
    {
        if (previewTheme>=0) { ThemePreview(); return; }
        Label(multiplayer?"Equip your own tiles":"Who are you shopping for?",0,211,850,24,Mint);
        for (int seat=0;seat<(multiplayer?1:4);seat++)
        {
            int id=seat;
            float x=multiplayer?0:(id-1.5f)*202;
            bool active=id==editing;
            Click(Box("Seat "+Names[id],x,122,188,92,active ? Gold : new Color32(27,73,77,255)),
                ()=>{ editing=id; Draw(); });
            Label(Names[id],x,139,180,28,active ? Dark : Paper,true);
            Label(DominoArt.Titles[themes[id]],x,104,180,23,active ? Dark : Mint);
        }
        for (int theme=0;theme<DominoArt.Titles.Length;theme++)
        {
            if(!Visible(sets,theme))continue;
            int id=theme;
            float x=(id-3)*124;
            int owner=Owner(id);
            bool active=editing==owner;
            if (active) Box("Selection",x,-85,122,264,Gold);
            Click(Box("Pick "+DominoArt.Titles[id],x,-85,114,256,new Color32(20,61,66,255)),()=>{if(!loading && (Session==null || walletReady))OpenSample(id);});
            Box("Sample",x,-49,68,136,Color.white,art.Face(5,3,id));
            Label(DominoArt.Titles[id],x,-143,114,22,Paper,true);
            string caption=Owns(id) ? (owner<0 ? "Available" : Names[owner]) : ThemeCost(id);
            Label(caption,x,-181,112,19,active || !Owns(id) ? Gold : Mint);
        }
        Label(notice ?? "Preview any theme for free. Tap a tile to see it in play.",0,-246,840,21,Mint);
        ActionButton(home?"Home":"To table",0,-301,Resume);
    }

    string ThemeCost(int id) => themePrices[id]+" "+(string)sets[id]["currency"];

    void OpenSample(int id)
    {
        previewTheme=(id+DominoArt.Titles.Length)%DominoArt.Titles.Length;
        notice=null;
        confirm=-1;
        Draw();
    }

    void ThemePreview()
    {
        int id=previewTheme;
        Box("Sample felt",0,60,838,338,Color.white,art.Felt);
        Label("TABLE PREVIEW",0,199,460,19,Mint,true);
        int[] chain={6,2,4,1,5};
        for(int i=0;i<4;i++)
        {
            var face=Box("Board sample",(i-1.5f)*145,136,70,140,Color.white,art.Face(chain[i],chain[i+1],id));
            face.rectTransform.localRotation=Quaternion.Euler(0,0,90);
        }
        Label("YOUR HAND",-116,71,290,18,Mint,true);
        Label("OTHERS SEE",169,71,228,18,Mint,true);
        for(int i=0;i<3;i++) Box("Hand sample",-210+i*94,-21,75,150,Color.white,art.Face(i,6-i,id));
        for(int i=0;i<2;i++) Box("Back sample",125+i*88,-21,75,150,Color.white,art.Back(id));
        for(int step=-1;step<=1;step+=2)
        {
            int offset=step;
            Click(Box("Browse "+step,step*355,50,88,88,Dark),()=>{
                int next=id;
                do { next=(next+offset+DominoArt.Titles.Length)%DominoArt.Titles.Length; }
                while(!Visible(sets,next) && next!=id);
                OpenSample(next);
            });
            Label(step<0 ? "<" : ">",step*355,53,80,43,Paper,true);
        }
        int other=Owner(id);
        bool available=Owns(id);
        string status=other==editing ? "Equipped by "+Names[editing] :
            other>=0 ? "Swap the themes of "+Names[editing]+" and "+Names[other] :
            available ? "Available for "+Names[editing] : "Unlock for all four seats for "+ThemeCost(id)+".";
        Label(notice ?? status,0,-153,850,23,Mint);
        ActionButton("Back",-152,-252,()=>{if (!loading) Resume();});
        if (available)
        {
            ActionButton(other==editing ? "Equipped" : other>=0 ? "Swap" : "Equip",152,-252,()=>{
                if(loading)return;
                previewTheme=-1;
                Assign(id);
            });
            return;
        }
        ActionButton(Session==null ? "Offline" : loading ? "Loading..." : "Buy set",152,-252,()=>{
            if (Session==null || loading || !walletReady) return;
            notice=null;
            confirm=id;
            Draw();
        });
    }

    public DominoSession Session { get; private set; }
    string error;
    bool wasLive;

    bool rooms, multiplayer, waiting, expired, host;
    int duration=86400, seated;
    string roomId, deadline, roster, roomHint;
    int capacity=4;
    bool quickRoom, blitz;
    TextMeshProUGUI blitzLabel;
    double blitzEnd;
    int lastSecond;
    void UpdateBlitz()
    {
        if(!blitz || !blitzLabel || Game==null || Game.Finished || expired)return;
        int seconds=Mathf.Clamp(Mathf.CeilToInt((float)(blitzEnd-Time.realtimeSinceStartupAsDouble)),0,60);
        if(seconds!=lastSecond){
            lastSecond=seconds;
            blitzLabel.text="BLITZ   "+(seconds/60)+":"+(seconds%60).ToString("00");
            blitzLabel.color=seconds<=10 ? new Color32(255,112,88,255) : Gold;
        }
        if(seconds==0 && !Session.Busy && Time.unscaledTime>=checkExpiry){
            checkExpiry=Time.unscaledTime+2;
            Session.Request();
        }
    }
    float checkExpiry;
    async void LeaveQueue()
    {
        var source=Session;
        if(source.Busy)return;
        bool left=await source.CancelQuick();
        if(!this || Session!=source)return;
        if(!left){source.Refresh();return;}
        roomId=null;Game=null;
        quickRoom=waiting=multiplayer=false;
        rooms=true;Draw();
    }

    async void LeavePrivateRoom()
    {
        var source=Session;
        if(source.Busy)return;
        bool left=await source.LeaveRoom();
        if(!this || Session!=source)return;
        if(!left){source.Refresh();return;}
        roomId=null;Game=null;
        quickRoom=waiting=multiplayer=false;
        rooms=true;Draw();
    }

    void Rooms()
    {
        Box("Lobby trim",0,0,888,770,Brass);
        Box("Lobby",0,0,880,762,Dark);
        Label(Application.productName,0,338,810,22,Gold,true);
        if(waiting){
            ChatButton(325,330);
            Label(quickRoom?"Quick Match":"Private room",0,270,820,44,Paper,true);
            Label(seated+" of "+capacity+" seated   /   "+(capacity==4?"Block":"Draw")+(blitz?"   /   Blitz 60s":""),0,209,810,25,Mint);
            for(int i=0;i<capacity;i++){
                float x=(i-(capacity-1)*.5f)*195;
                Box("Seat "+i,x,80,176,182,new Color32(19,65,69,255));
                if(i<seated)Box("Player "+i,x,102,48,96,Color.white,art.Back(themes[i]));
                else Label("+",x,102,154,48,Mint);
                Label(i<seated?Names[i]:"Waiting",x,21,169,22,i<seated?Paper:Mint,true);
            }
            if(quickRoom){
                Label("Starts automatically with four people. No bots.",0,-96,810,26,Paper);
                Label(blitz?"BLITZ   /   1 minute per turn":"5 minutes per turn",0,-145,810,22,Mint);
                ActionButton("Leave queue",0,-269,LeaveQueue);
                return;
            }
            Label(roomId,0,-64,815,24,Mint);
            ActionButton("Copy code",-143,-135,()=>{GUIUtility.systemCopyBuffer=roomId;roomHint="Room code copied";Draw();});
            ActionButton("Invite friends",143,-135,OpenFriends);
            Label(roomHint??(host?"Start once every seat is filled.":"Waiting for the host."),0,-201,814,22,Mint);
            ActionButton("Home",-270,-281,GoHome);
            ActionButton("Leave room",host && seated==capacity?0:270,-281,LeavePrivateRoom);
            if(host && seated==capacity)ActionButton("Start match",270,-281,()=>Session.Request("start"));
            return;
        }
        Label("Game lobby",0,280,790,44,Paper,true);
        HomeButton("Quick Match   /   5 min",-199,201,382,Gold,Dark,()=>Session.Request("quick",seconds:300));
        HomeButton("Blitz   /   1 min",199,201,382,Mint,Dark,()=>Session.Request("quick",seconds:60));
        Label("4 players   /   Time per turn   /   No bots",0,143,844,21,Mint);
        Label("Draw until a tile fits or the stock runs out",0,83,832,24,Paper,true);
        for(int n=1;n<=3;n++){
            int size=n;
            float x=(n-2)*262;
            ActionButton(n==1?"Solo":n+" players",x,16,()=>{
                if(size==1) Session.Request("new",seats:2);
                else Session.Request("host",seconds:duration,seats:size);
            });
            Label(n==1?"vs computer":n==2?"14 in stock":"7 in stock",x,-40,250,21,Mint);
        }
        Label("Private rooms   /   Time per turn",0,-104,812,22,Paper);
        ActionButton(duration==86400?"1 day":duration==3600?"1 hour":duration==60?"Blitz 1 min":"5 minutes",-135,-167,()=>{
            duration=duration==86400?3600:duration==3600?300:duration==300?60:86400;Draw();
        });
        ActionButton("4 player block",135,-167,()=>Session.Request("host",seconds:duration));
        Label(roomHint??(expired?"Previous turn expired":"Copy a friend’s room code to join."),0,-229,844,22,Mint);
        HomeButton("Home",-285,-305,168,Gold,Dark,GoHome);
        HomeButton("My tables",-95,-305,168,Velvet,Paper,OpenInbox);
        HomeButton("Join copied",95,-305,180,Gold,Dark,()=>{
            string id=GUIUtility.systemCopyBuffer?.Trim()??"";
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[0-9a-fA-F]{24}$")){roomHint="Copy a valid room code first.";Draw();return;}
            Session.Request("join",room:id.ToLowerInvariant());
        });
        HomeButton("Friends",285,-305,168,Velvet,Paper,OpenFriends);
    }

    void ApplyServer(Newtonsoft.Json.Linq.JObject state)
    {
        bool sameTurn=roomId==(string)state["_id"] && Session.Revision==(int)state["__v"];
        int previousCount=Game?.Board.Count??0;
        bool playing = !sameTurn && Game!=null && !Game.Finished && roomId==(string)state["_id"];
        bool changed=roomId!=(string)state["_id"] || waiting && (string)state["status"]!="waiting";
        roomId=(string)state["_id"];
        multiplayer=!(bool)state["practice"];
        waiting=(string)state["status"]=="waiting";
        expired=(string)state["status"]=="expired";
        if (changed) {
            rooms=false;roomHint=null;
            friendsOpen=inviteAfterHost && waiting;
            inviteAfterHost=false;
            if(friendsOpen){friendNote=null;nextFriends=0;}
        }
        var players=(Newtonsoft.Json.Linq.JArray)state["players"];
        int local=(int?)state["viewerIndex"]??0;
        seated=players.Count;
        capacity=(int?)state["maxPlayers"]??4;
        blitz=(int?)state["turnSeconds"]==60;
        if(blitz && state["turnDeadline"]?.Type==Newtonsoft.Json.Linq.JTokenType.Date){
            var end=state["turnDeadline"].ToObject<System.DateTime>().ToUniversalTime();
            var now=System.DateTimeOffset.FromUnixTimeMilliseconds((long?)state["serverNow"]??System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            blitzEnd=Time.realtimeSinceStartupAsDouble+(end-now.UtcDateTime).TotalSeconds;
        }
        quickRoom=(bool?)state["quick"]??false;
        host=local==0;
        roster="";
        for(int i=0;i<seated;i++){
            string name=(string)players[(local+i)%seated]["displayName"]??"Player";
            Names[i]=i==0?"You":name.Substring(0,System.Math.Min(10,name.Length)).Replace("<","");
            seatLooks[i]=multiplayer?players[(local+i)%seated]["character"]?.ToObject<int[]>():null;
            if(multiplayer){
                themes[i]=Mathf.Clamp((int?)players[(local+i)%seated]["theme"]??0,0,DominoArt.Titles.Length-1);
                seatEffects[i]=Mathf.Clamp((int?)players[(local+i)%seated]["effect"]??0,0,FxNames.Length-1);
            }
            roster+=(i==0?"":"    /    ")+Names[i];
        }
        error=null;
        if(!sameTurn && multiplayer)CheckMoves(state,changed || Session.Revision<0);
        if(waiting || expired){Game=null;Draw();return;}
        deadline=state["turnDeadline"]==null?"":state["turnDeadline"].ToObject<System.DateTime>().ToLocalTime().ToString("MMM d HH:mm");
        if(sameTurn && Game!=null) { Draw();return; }
        Game = new CutthroatMatch(state);
        roundPaid=(int?)state["lastReward"];
        winPaid=(int?)state["lastBonus"];
        if (changed || !walletReady || Game.Finished) Wallet();
        error = null;
        selected = null;
        recent = "";
        var last = state["lastMove"];
        if (last!=null && (int)last["roundNumber"]==Game.Round)
        {
            var t = last["tile"] as Newtonsoft.Json.Linq.JObject;
            recent = Names[((int)last["turnIndex"]+seated-local)%seated] + (last["drawn"]!=null ? " drew "+last["drawn"] : t?["left"]==null ? " passed" :
                " played "+t["left"]+" : "+t["right"]);
        }
        nextMove = Time.unscaledTime+.65f;
        if (playing && !HasRecap && !rooms && last!=null && editing<0 && !showroom) FinishOrDraw((string)last["side"]=="left",Game.Board.Count==previousCount+1 && last["tile"]?["left"]!=null);
        else Draw();
    }

    void Offline()
    {
        store?.Dispose();
        store=null;
        Session?.Dispose();
        Session=null;
        character=null;
        equipped=0;
        unlocked=new[]{0,1,2,3,4};
        for (int i=0;i<4;i++) themes[i]=i;
        LoadThemes();
        loading=walletReady=false;
        walletVersion++;
        error=null;
        selected=null;
        recent="";
        home=rooms=multiplayer=waiting=expired=false;
        Names[1]="Maya";Names[2]="Leo";Names[3]="Jules";
        Game=new CutthroatMatch();
        nextMove=Time.unscaledTime+1;
        Draw();
    }

    public void Open(RectTransform parent, string endpoint=null)
    {
        canvas = parent;
        // Keep the old testing controls out of keyboard and pointer navigation.
        foreach (var button in canvas.GetComponentsInChildren<Button>())
            if (button.name == "TestButton" || button.name == "TestLeftButton" || button.name == "TestRightButton")
                button.gameObject.SetActive(false);
        art = new DominoArt();
        if (endpoint==null) { Offline(); return; }
#if UNITY_STANDALONE
        Application.runInBackground=true;
        string server=DominoSession.Option("-dominoServer");
        if(System.Uri.TryCreate(server,System.UriKind.Absolute,out var uri) && uri.Scheme=="https" && uri.UserInfo=="")
            endpoint=server;
#endif
        gameEndpoint=endpoint;
        BeginAccount();
    }

    void OnDestroy() { ClearToast(); CloseChat(); store?.Dispose(); Session?.Dispose(); art?.Dispose(); }

    void Update()
    {
        if (!canvas) return;
        if(chatPanel && Input.GetKeyDown(KeyCode.Escape)){CloseChat();return;}
        if(helpOpen && Input.GetKeyDown(KeyCode.Escape)){CloseHelp();return;}
        if(inboxOpen && Input.GetKeyDown(KeyCode.Escape)){CloseInbox();return;}
        if(dailyPopup && Input.GetKeyDown(KeyCode.Escape)){DismissDaily();return;}
        if(profileOpen && Input.GetKeyDown(KeyCode.Escape)){CloseProfile();return;}
        if(gameSettings && Input.GetKeyDown(KeyCode.Escape)){CloseGameSettings();return;}
        TickChat();
#if UNITY_STANDALONE && !UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Escape)) { if (confirm>=0) { confirm=-1;notice=null;Draw(); } else if (showroom) { if(!finishing) {showroom=false;confirm=-1;Draw();} } else if (editing>=0) Resume(); else Application.Quit(); }
#endif
        if (finishing) return;
        if (lastSize != canvas.rect.size) Draw();
        if(accountScreen || submitting || HasRecap)return;
        FriendsTick();
        if(home){
            if(!loading && !showroom && editing<0 && resetTime>0 && Time.realtimeSinceStartupAsDouble>=resetTime){
                resetTime=0;Wallet();
            }
            return;
        }
        if (error!=null) { if(Session?.Recovering==true) Session.Tick(); return; }
        if (Session!=null)
        {
            Session.Tick();
            UpdateBlitz();
            if (Session.Live!=wasLive) { wasLive=Session.Live; Draw(); }
            if (Session.Busy || Game==null) return;
        }
        if (dealing || editing>=0 || showroom || multiplayer || rooms) return;
        if (!Game.Finished && Game.Turn != 0 && Time.unscaledTime >= nextMove)
        {
            if (Session!=null) { Session.Request("bot"); return; }
            var t = Game.Pick();
            Play(t, Game.Fits(t,true));
        }
    }

    void Play(Domino tile, bool left)
    {
        if (Session!=null) { Session.Request("play",tile,left); return; }
        int seat = Game.Turn;
        if (!Game.Move(tile,left)) return;
        recent = Names[seat] + (tile == null ? " passed" : " played " + tile.left + " : " + tile.right);
        selected = null;
        nextMove = Time.unscaledTime + 1.05f;
        FinishOrDraw(left,tile!=null);
    }

    void Continue()
    {
        if (!Game.Finished) return;
        if (multiplayer && Game.MatchOver) { rooms=true;Draw();return; }
        if (Session!=null) { Session.Request(Game.MatchOver ? "new" : "deal",seats:Game.Seats); return; }
        if (Game.MatchOver) Game = new CutthroatMatch();
        else Game.Deal();
        recent = "";
        nextMove = Time.unscaledTime + 1;
        Draw();
    }

    RectTransform Node(string id,float x,float y,float width,float height)
    {
        var rt = (RectTransform)new GameObject(id,typeof(RectTransform)).transform;
        rt.SetParent(counter ? counter : root,false);
        rt.sizeDelta = new Vector2(width,height);
        rt.anchoredPosition = new Vector2(x,y);
        return rt;
    }

    Image Box(string id,float x,float y,float width,float height,Color color,Sprite sprite=null)
    {
        var img = Node(id,x,y,width,height).gameObject.AddComponent<Image>();
        img.sprite = sprite ? sprite : art.Panel;
        if (!sprite) img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI Label(string text,float x,float y,float width,float size,Color color,bool bold=false)
    {
        var label = Node(text,x,y,width,size*1.6f).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = color;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    void Click(Image img,UnityEngine.Events.UnityAction action)
    {
        img.raycastTarget = true;
        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        button.onClick.AddListener(action);
    }

    void ActionButton(string title,float x,float y,UnityEngine.Events.UnityAction action)
    {
        Click(Box(title,x,y,235,64,Gold),action);
        Label(title,x,y,230,28,Dark,true);
    }

    string Score(int seat) => Game.Wins[seat] + (Game.Wins[seat]==1 ? " win" : " wins");

    void Draw()
    {
        if(dragFace && !movingToDragLayer){ dragFace=null; selected=null; }
        chainFaces.Clear();
        destinations.Clear();
        counter=null;
        lastSize = canvas.rect.size;
        if (lastSize.x<=0 || lastSize.y<=0) return;
        if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
        root = (RectTransform)new GameObject("Cutthroat",typeof(RectTransform)).transform;
        root.SetParent(canvas,false);
        float scale = Mathf.Min(lastSize.x/920,lastSize.y/820);
        root.localScale = Vector3.one*scale;
        w = lastSize.x/scale;
        h = lastSize.y/scale;
        root.sizeDelta = new Vector2(w,h);
        var felt = Box("Felt",0,0,w,h,Color.white,art.Felt);
        felt.raycastTarget = true;
        if(home || rooms || waiting || expired || error!=null || finishing || accountScreen)gameSettings=false;
        if(home || rooms || waiting || expired || accountScreen || error!=null || HasRecap)dealing=false;
        if(accountScreen){character=null;helpOpen=inboxOpen=false;AccountScreen();return;}
        if(HasRecap){DrawRecap();return;}
        if(helpOpen){HelpScreen();return;}
        if(inboxOpen){InboxScreen();return;}
        if (error!=null)
        {
            Label(Session?.Recovering==true ? "Reconnecting to server..." : error,0,65,w-60,30,Paper,true);
            if(Session.Expired) ActionButton("Sign in",-135,-25,SwitchPlayer);
            else ActionButton("Retry",-135,-25,()=>{if(Session.Busy)return;error=null; Game=null; Draw(); Session.Refresh();});
            ActionButton("Play offline",135,-25,Offline);
            return;
        }
        if(friendsOpen){FriendsScreen();return;}
        if(home){
            if(!finishing){
                if(showroom || editing>=0) Merchant(); else HomeScreen();
            }
            return;
        }
        if (rooms || waiting || expired) { Rooms(); return; }
        if (Game==null) { Label("Connecting to server...",0,0,w-40,34,Paper,true); return; }
        if (!finishing && (showroom || editing>=0)) { Merchant(); return; }
        if (showroom) return;
        float top = h/2;
        Box("Header",0,top-38,w+60,76,Dark);
        Box("Emblem",50-w/2,top-38,25,50,Color.white,art.Face(2,3,themes[0])).rectTransform.localRotation = Quaternion.Euler(0,0,15);
        if(Session!=null) Click(Box("Home",203-w/2,top-38,242,68,Dark),GoHome);
        Label(Session==null?Application.productName:"HOME  >",203-w/2,top-26,270,Session==null?22:30,Paper,true);
        blitzLabel=Label(Session==null ? "OFFLINE" : multiplayer ? (Session.Live ? "LIVE" : "SYNC")+"  "+deadline : "PRACTICE",
            203-w/2,top-57,270,18,Mint,true);
        lastSecond=-1;
        UpdateBlitz();
        Box("Trim",0,top-77,w+60,2,Gold);
        if(multiplayer) ChatButton(78,top-38);
        Label(multiplayer?"Round "+Game.Round:Game.Seats<4?"R"+Game.Round+"  /  Stock "+Game.Stock:"Round " + Game.Round+"   /   First to 6",multiplayer?-67:24,top-38,multiplayer?128:280,multiplayer?16:24,Mint);
        HomeButton("Settings",w/2-139,top-38,220,Gold,Dark,()=>{
            if(finishing || dragFace)return;
            gameSettings=!gameSettings;
            Draw();
        });
        if(gameSettings){GameSettingsScreen();return;}
        CheckDeal();
        float span = Mathf.Min(460,(w-64)/(Game.Seats-1));
        for (int i=1;i<Game.Seats;i++)
        {
            float x = (i-Game.Seats*.5f)*span;
            bool active = !Game.Finished && Game.Turn == i;
            int count=Game.Count(i);
            Box("Seat "+i,x,top-155,span-14,136,active ? Gold : Dark);
            bool hasLook=multiplayer && seatLooks[i]?.Length==10;
            var title=Label(Names[i]+"  /  "+DominoArt.Titles[themes[i]],x+(hasLook?22:0),top-106,span-(hasLook?90:30),22,active ? Dark : Paper,true);
            title.enableAutoSizing=true;
            title.fontSizeMin=14;
            Label(Score(i)+"   /   "+count+(count==1 ? " tile" : " tiles"),x,top-132,span-26,19,active ? Dark : Mint);
            if(multiplayer)Character(seatLooks[i],x-span*.5f+36,top-119,44,true);
            if(dealing)continue;
            float width=Mathf.Min(34,(span-44)/Mathf.Max(7,count)-4);
            for(int j=0;j<count;j++)
            {
                float tileX=x+(j-(count-1)*.5f)*(width+4);
                Box("Seat "+i+" back "+j,tileX,top-181,width,width*2,Color.white,art.Back(themes[i]));
            }
        }

        if(!dealing)DrawBoard(36,h-556);
        float bottom = -top;
        Box("Rack",0,bottom+108,w+60,216,Dark);
        Box("Rail",0,bottom+216,w+60,3,Gold);
        Label((Session?.DisplayName??"YOU")+"    /    "+DominoArt.Titles[themes[0]]+"    /    "+Score(0),0,bottom+197,560,22,Gold,true);
        Character(character,-w/2+42,bottom+183,52,true);
        if(dealing){StartCoroutine(DealTiles(span));return;}
        float step=Mathf.Min(94,(w-54)/Mathf.Max(1,Game.Hands[0].Count));
        float unit=Mathf.Min(74,step-6);
        bool hints=Highlights;
        var hand = Game.Hands[0];
        for (int i=0;i<hand.Count;i++)
        {
            Domino t = hand[i];
            bool legal = !Game.Finished && Game.Turn == 0 && (Game.Fits(t,true) || Game.Fits(t,false));
            float x = (i-(hand.Count-1)*.5f)*step;
            float y = bottom+87+(t==selected ? 10 : legal && hints ? 7 : 0);
            if (t==selected && movingToDragLayer){
                Box("Empty slot",x,y,unit,unit*2,Shade);
                continue;
            }
            if (legal && (hints || t==selected)) Box("Legal move",x,y,Mathf.Min(step-2,unit+12),unit*2+12,t==selected ? Mint : Gold);
            var face = Box("Hand "+t,x,y,unit,unit*2,!hints || legal || Game.Turn!=0 ? Color.white : new Color(.72f,.72f,.72f,1),art.Face(t.left,t.right,themes[0]));
            if (legal)
            {
                if(hints) Box("Move marker",x,bottom+7,Mathf.Min(42,unit),7,t==selected ? Mint : Gold);
                BindHand(face,t);
            }
        }

        float bar = bottom+263;
        if (finishing) return;
        if (Game.Finished)
        {
            string result = Game.Winner<0 ? "Blocked  /  No point" :
                (Game.Winner==0 ? "You win" : Names[Game.Winner]+" wins")+(Game.MatchOver ? " the match!" : " the round!");
            Label(result,-135,bar+7,500,32,Paper,true);
            if (Game.Winner>=0 && Game.Count(Game.Winner)>0)
                Label("Blocked  /  Lowest pip total",-135,bar-25,490,22,Mint);
            if (Session!=null)
                Label("+"+((roundPaid??reward)+(Game.Winner==0 ? (winPaid??bonus) : 0))+" Coins",w/2-109,bottom+195,206,22,Gold,true);
            ActionButton(Game.MatchOver ? (multiplayer ? "Rooms" : "New match") : "Next round",185,bar,Continue);
        }
        else if (selected!=null)
        {
            Label(Game.Board.Count==0 ? "Place the tile in the glowing center" :
                destinations.Count==1 ? "Place on the glowing end" : "Choose a glowing end",
                0,bar,w-40,29,Mint,true);
        }
        else if (Game.Turn == 0 && !Game.CanPlay(0))
        {
            Label("No matching tile",-135,bar,360,30,Paper);
            if(Game.Stock>0)ActionButton("Draw",145,bar,()=>{PlaySfx(DominoSfxKind.Draw);Session.Request("draw");});
            else ActionButton("Pass",145,bar,()=>{PlaySfx(DominoSfxKind.Pass);Play(null,false);});
        }
        else
        {
            string hint = Game.Turn == 0 ? (hints?"Your turn  /  Tap or drag a highlighted tile":"Your turn  /  Tap or drag a tile") : Names[Game.Turn]+(multiplayer ? " to play" : " is thinking...");
            Label(hint,0,bar+9,w-40,30,Paper,true);
            Label(recent,0,bar-24,w-40,22,Mint);
        }
    }

    void DrawBoard(float center,float height)
    {
        int n = Game.Board.Count;
        if (n==0)
        {
            if(selected!=null) Target(0,center,true,0,0,true);
            else Label(Game.Winner<0 ? Game.OpeningLeft+" | "+Game.OpeningRight+" opens" : Names[Game.Turn]+" to open",0,center,w-50,44,Paper,true);
            return;
        }
        // Measure in tile widths. Each bend connects the outer pips of two rows.
        // A double on the bend itself stays upright as the connector.
        var points = new Vector2[n];
        var best = new Vector2[n];
        float s=0;
        int columns=n;
        float HalfWidth(int i) => Game.Board[i].left==Game.Board[i].right ? .5f : 1f;
        float HalfHeight(int i) => 1.5f-HalfWidth(i);
        for (int c=n;c>=1;c--)
        {
            float x=0,y=0,minX=0,maxX=0,minY=0,maxY=0;
            for(int i=0;i<n;i++)
            {
                int col=i%(c+1);
                int direction=i/(c+1)%2==0 ? 1 : -1;
                bool connector=col==c;
                float dx=connector ? .5f : HalfWidth(i);
                float dy=connector ? 1f : HalfHeight(i);
                if(connector)
                {
                    x+=direction*(HalfWidth(i-1)-.5f);
                    y-=HalfHeight(i-1)+1.08f;
                }
                else if(i>0 && col==0)
                {
                    x+=direction*(dx-.5f);
                    y-=dy+1.08f;
                }
                else if(i>0) x+=direction*(HalfWidth(i-1)+.08f+dx);
                points[i]=new Vector2(x,y);
                minX=Mathf.Min(minX,x-dx);
                maxX=Mathf.Max(maxX,x+dx);
                minY=Mathf.Min(minY,y-dy);
                maxY=Mathf.Max(maxY,y+dy);
            }
            float candidate=Mathf.Min(94,(w-180)/(maxX-minX),height/(maxY-minY));
            if(candidate<=s) continue;
            s=candidate;
            columns=c;
            var middle=new Vector2(minX+maxX,minY+maxY)*.5f;
            for(int i=0;i<n;i++) best[i]=points[i]-middle;
        }
        for(int i=0;i<n;i++)
        {
            bool reverse=i/(columns+1)%2==1, bend=i%(columns+1)==columns;
            float x=best[i].x*s, y=center+best[i].y*s;
            var t=Game.Board[i];
            float reach=(bend ? .5f : HalfWidth(i))*s;
            var sprite = art.Face(t.left,t.right,themes[int.Parse(t.ownerId)]);
            float angle = bend || t.left==t.right ? 0 : reverse ? -90 : 90;
            var shadow = Box("Shadow",x,y-4,s,s*2,Shade,sprite);
            var face = Box("Board "+t,x,y,s,s*2,Color.white,sprite);
            chainFaces.Add(face);
            shadow.rectTransform.localRotation = face.rectTransform.localRotation = Quaternion.Euler(0,0,angle);
            if (finishing && i==landingIndex)
            {
                landingFace=face;
                shadow.enabled=!finishing;
            }
            if (i==0) Target(x-reach-39,y,true,-1,n==1?reach:Mathf.Min(reach,s));
            if (i==n-1) Target(x+(reverse ? -1 : 1)*(reach+39),y,false,reverse?-1:1,n==1?reach:Mathf.Min(reach,s));
        }
    }

}
