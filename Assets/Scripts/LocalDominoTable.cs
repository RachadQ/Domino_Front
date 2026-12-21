using UnityEngine;
using TMPro;
using Image = UnityEngine.UI.Image;
using Button = UnityEngine.UI.Button;

public sealed class LocalDominoTable : MonoBehaviour
{
    static readonly string[] Names = {"You","Maya","Leo","Jules"};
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
    int editing = -1;

    void LoadThemes()
    {
        string saved = PlayerPrefs.GetString(ThemeKey,"");
        if (saved.Length != themes.Length) return;
        for (int i=0;i<saved.Length;i++)
            if (saved[i]<'0' || saved[i]-'0'>=DominoArt.Titles.Length || saved.IndexOf(saved[i])!=i) return;
        for (int i=0;i<themes.Length;i++) themes[i]=saved[i]-'0';
    }

    void Assign(int theme)
    {
        int other = System.Array.IndexOf(themes,theme);
        if (other>=0) themes[other]=themes[editing];
        themes[editing]=theme;
        Draw();
    }

    void Resume()
    {
        PlayerPrefs.SetString(ThemeKey,string.Concat(themes));
        PlayerPrefs.Save();
        editing=-1;
        nextMove=Time.unscaledTime+1;
        Draw();
    }

    void ThemeMenu()
    {
        Box("Palette",0,0,884,664,Dark);
        Label("Tile themes",0,268,800,44,Paper,true);
        Label("Choose a player, then a finish. Choosing a taken finish swaps it.",0,211,850,24,Mint);
        for (int seat=0;seat<4;seat++)
        {
            int id=seat;
            float x=(id-1.5f)*202;
            bool active=id==editing;
            Click(Box("Seat "+Names[id],x,122,188,92,active ? Gold : new Color32(27,73,77,255)),
                ()=>{ editing=id; Draw(); });
            Label(Names[id],x,139,180,28,active ? Dark : Paper,true);
            Label(DominoArt.Titles[themes[id]],x,104,180,23,active ? Dark : Mint);
        }
        for (int theme=0;theme<DominoArt.Titles.Length;theme++)
        {
            int id=theme;
            float x=(id-2)*162;
            int owner=System.Array.IndexOf(themes,id);
            bool active=editing==owner;
            if (active) Box("Selection",x,-88,158,276,Gold);
            Click(Box("Pick "+DominoArt.Titles[id],x,-88,148,266,new Color32(20,61,66,255)),()=>Assign(id));
            Box("Sample",x,-51,79,158,Color.white,art.Face(5,3,id));
            Label(DominoArt.Titles[id],x,-155,148,26,Paper,true);
            Label(owner<0 ? "Available" : Names[owner],x,-190,148,21,active ? Gold : Mint);
        }
        ActionButton("Done",0,-274,Resume);
    }

    public DominoSession Session { get; private set; }
    string error;
    bool wasLive;

    void ApplyServer(Newtonsoft.Json.Linq.JObject state)
    {
        Game = new CutthroatMatch(state);
        error = null;
        selected = null;
        recent = "";
        var last = state["lastMove"];
        if (last!=null && (int)last["roundNumber"]==Game.Round)
        {
            var t = last["tile"] as Newtonsoft.Json.Linq.JObject;
            recent = Names[(int)last["turnIndex"]] + (t?["left"]==null ? " passed" :
                " played "+t["left"]+" : "+t["right"]);
        }
        nextMove = Time.unscaledTime+.65f;
        Draw();
    }

    void Offline()
    {
        Session?.Dispose();
        Session=null;
        error=null;
        selected=null;
        recent="";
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
        LoadThemes();
        if (endpoint==null) { Offline(); return; }
        Session = new DominoSession(endpoint,ApplyServer,message=>{ error=message; Draw(); });
        Draw();
        Session.Request();
    }

    void OnDestroy() { Session?.Dispose(); art?.Dispose(); }

    void Update()
    {
        if (!canvas) return;
#if UNITY_STANDALONE && !UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Escape)) { if (editing>=0) Resume(); else Application.Quit(); }
#endif
        if (lastSize != canvas.rect.size) Draw();
        if (error!=null) return;
        if (Session!=null)
        {
            Session.Tick();
            if (Session.Live!=wasLive) { wasLive=Session.Live; Draw(); }
            if (Session.Busy || Game==null) return;
        }
        if (editing>=0) return;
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
        Draw();
    }

    void Choose(Domino t)
    {
        if (Game.Turn != 0 || Game.Finished || Session?.Busy==true) return;
        bool left = Game.Fits(t,true), right = Game.Fits(t,false);
        if (!left && !right) return;
        if (left && right && Game.Board.Count > 0 && Game.Left != Game.Right)
        {
            selected = selected == t ? null : t;
            Draw();
        }
        else Play(t,left);
    }

    void Continue()
    {
        if (!Game.Finished) return;
        if (Session!=null) { Session.Request(Game.MatchOver ? "new" : "deal"); return; }
        if (Game.MatchOver) Game = new CutthroatMatch();
        else Game.Deal();
        recent = "";
        nextMove = Time.unscaledTime + 1;
        Draw();
    }

    RectTransform Node(string id,float x,float y,float width,float height)
    {
        var rt = (RectTransform)new GameObject(id,typeof(RectTransform)).transform;
        rt.SetParent(root,false);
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

    void Label(string text,float x,float y,float width,float size,Color color,bool bold=false)
    {
        var label = Node(text,x,y,width,size*1.6f).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = color;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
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
        if (error!=null)
        {
            Label(error,0,65,w-60,30,Paper,true);
            ActionButton("Retry",-135,-25,()=>{error=null; Game=null; Draw(); Session.Refresh();});
            ActionButton("Play offline",135,-25,Offline);
            return;
        }
        if (Game==null) { Label("Connecting to server...",0,0,w-40,34,Paper,true); return; }
        if (editing>=0) { ThemeMenu(); return; }
        float top = h/2;
        Box("Header",0,top-38,w+60,76,Dark);
        Box("Emblem",50-w/2,top-38,25,50,Color.white,art.Face(2,3,themes[0])).rectTransform.localRotation = Quaternion.Euler(0,0,15);
        Label("CUTTHROAT",203-w/2,top-26,270,30,Paper,true);
        Label(Session==null ? "OFFLINE" : Session.Live ? "SERVER  /  LIVE" : "SERVER  /  HTTP",
            203-w/2,top-57,270,18,Mint,true);
        Box("Trim",0,top-77,w+60,2,Gold);
        Label("Round " + Game.Round+"   /   First to 6",24,top-38,280,24,Mint);
        Click(Box("Themes",w/2-118,top-38,184,54,Gold),()=>{ editing=0; Draw(); });
        Label("Themes",w/2-118,top-38,180,26,Dark,true);
        float span = Mathf.Min(360,(w-64)/3);
        for (int i=1;i<4;i++)
        {
            float x = (i-2)*span;
            bool active = !Game.Finished && Game.Turn == i;
            Box(Names[i],x,top-127,span-16,74,active ? Gold : Dark);
            Box("Seat tile "+i,x-span/2+45,top-127,28,56,Color.white,art.Face(2,4,themes[i]));
            Label(Names[i]+"  /  "+DominoArt.Titles[themes[i]],x+18,top-113,span-72,23,active ? Dark : Paper,true);
            int count = Game.Count(i);
            Label(Score(i)+"   /   "+count+(count==1 ? " tile" : " tiles"),x+18,top-143,span-72,21,active ? Dark : Mint);
        }

        DrawBoard(64,h-500);
        float bottom = -top;
        Box("Rack",0,bottom+108,w+60,216,Dark);
        Box("Rail",0,bottom+216,w+60,3,Gold);
        Label("YOU    /    "+DominoArt.Titles[themes[0]]+"    /    "+Score(0),0,bottom+197,400,25,Gold,true);
        float unit = Mathf.Min(74,(w-100)/8);
        var hand = Game.Hands[0];
        for (int i=0;i<hand.Count;i++)
        {
            Domino t = hand[i];
            bool legal = Game.Turn == 0 && (Game.Fits(t,true) || Game.Fits(t,false));
            float x = (i-(hand.Count-1)*.5f)*(unit+20);
            float y = bottom+87+(t==selected ? 10 : legal ? 7 : 0);
            if (legal) Box("Legal move",x,y,unit+12,unit*2+12,Gold);
            var face = Box("Hand "+t,x,y,unit,unit*2,legal || Game.Turn!=0 ? Color.white : new Color(.72f,.72f,.72f,1),art.Face(t.left,t.right,themes[0]));
            if (legal)
            {
                Box("Move marker",x,bottom+7,42,7,Gold);
                Click(face,()=>Choose(t));
            }
        }

        float bar = bottom+263;
        if (Game.Finished)
        {
            string result = Game.Winner<0 ? "Blocked  /  No point" :
                (Game.Winner==0 ? "You win" : Names[Game.Winner]+" wins")+(Game.MatchOver ? " the match!" : " the round!");
            Label(result,-135,bar+7,500,32,Paper,true);
            if (Game.Winner>=0 && Game.Count(Game.Winner)>0)
                Label("Blocked  /  Lowest pip total",-135,bar-25,490,22,Mint);
            ActionButton(Game.MatchOver ? "New match" : "Next round",185,bar,Continue);
        }
        else if (selected!=null)
        {
            ActionButton("Left  "+Game.Left,-135,bar,()=>Play(selected,true));
            ActionButton("Right  "+Game.Right,135,bar,()=>Play(selected,false));
        }
        else if (Game.Turn == 0 && !Game.CanPlay(0))
        {
            Label("No matching tile",-135,bar,360,30,Paper);
            ActionButton("Pass",145,bar,()=>Play(null,false));
        }
        else
        {
            string hint = Game.Turn == 0 ? "Your turn  /  Tap a highlighted tile" : Names[Game.Turn]+" is thinking...";
            Label(hint,0,bar+9,w-40,30,Paper,true);
            Label(recent,0,bar-24,w-40,22,Mint);
        }
    }

    void DrawBoard(float center,float height)
    {
        int n = Game.Board.Count;
        if (n==0)
        {
            Label(Game.Winner<0 ? "Double six opens" : Names[Game.Turn]+" to open",0,center,w-50,44,Paper,true);
            return;
        }
        // Snake through rows. A vertical tile bridges each pair of rows.
        // Choose the largest readable size that fits both dimensions.
        int columns = 1, rows = 1;
        float s = 0;
        for (int c=n;c>=1;c--)
        {
            int r = 1+n/(c+1);
            float candidate = Mathf.Min(94,(w-180)/(2.08f*c),height/(3.16f*r-2));
            if (candidate <= s) continue;
            s = candidate;
            columns = c;
            rows = r;
        }
        int used = columns;
        float step = 2.08f*s;
        float half = (used-1)*step/2;
        for (int i=0;i<n;i++)
        {
            int row = i/(columns+1), col = i%(columns+1);
            bool reverse = row%2==1, bend = col==columns;
            float x = (Mathf.Min(col,columns-1)*step-half)*(reverse ? -1 : 1);
            if (bend) x += (reverse ? -1 : 1)*s*.5f;
            float y = center+((rows-1)*.5f-row-(bend ? .5f : 0))*3.16f*s;
            var t = Game.Board[i];
            var sprite = art.Face(t.left,t.right,themes[int.Parse(t.ownerId)]);
            float angle = bend ? 0 : reverse ? -90 : 90;
            var shadow = Box("Shadow",x,y-4,s,s*2,Shade,sprite);
            var face = Box("Board "+t,x,y,s,s*2,Color.white,sprite);
            shadow.rectTransform.localRotation = face.rectTransform.localRotation = Quaternion.Euler(0,0,angle);
            if (i==0) EndBadge(x-s-39,y,true);
            if (i==n-1) EndBadge(x+(reverse ? -1 : 1)*((bend ? s*.5f : s)+39),y,false);
        }
    }

    void EndBadge(float x,float y,bool left)
    {
        var badge = Box(left ? "Left end" : "Right end",x,y,60,46,selected==null ? Dark : Gold);
        Label((left ? "L " : "R ")+(left ? Game.Left : Game.Right),x,y,60,22,selected==null ? Gold : Dark,true);
        if (selected!=null) Click(badge,()=>Play(selected,left));
    }
}
