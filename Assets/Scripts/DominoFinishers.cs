using UnityEngine;
using System.Collections;
using Image = UnityEngine.UI.Image;

public sealed partial class LocalDominoTable
{
    static readonly string[] FxNames = {"Gold Rush","Voltage","Meteor","Super Slam","Raise the Roof"};
    bool finishing, showroom;
    int landingIndex, equipped;
    Image landingFace;

    // Keep the table's measured bends, orientation, actual faces and seat themes.
    readonly System.Collections.Generic.List<Image> chainFaces=new System.Collections.Generic.List<Image>();

    sealed class FinishLayout
    {
        public Vector2 end;
        public float angle, width;
        public RectTransform[] pieces;
        public Vector2[] offsets;
    }

    FinishLayout FrameChain(float centerY,float maxWidth,float maxHeight)
    {
        var bounds=new Bounds();
        for(int i=0;i<chainFaces.Count;i++){
            var rect=chainFaces[i].rectTransform;
            var size=rect.rect.size;
            if(Mathf.Abs(rect.right.y)>.5f)size=new Vector2(size.y,size.x);
            var box=new Bounds(rect.anchoredPosition,size);
            if(i==0)bounds=box;else bounds.Encapsulate(box);
        }
        var last=landingFace.rectTransform;
        float scale=Mathf.Min(86/last.rect.width,maxWidth/bounds.size.x,maxHeight/bounds.size.y);
        Vector2 Map(RectTransform face)=>(face.anchoredPosition-(Vector2)bounds.center)*scale+Vector2.up*centerY;
        var layout=new FinishLayout{
            end=Map(last),angle=Mathf.DeltaAngle(0,last.localEulerAngles.z),width=last.rect.width*scale,
            pieces=new RectTransform[chainFaces.Count-1],offsets=new Vector2[chainFaces.Count-1]
        };
        int index=0;
        foreach(var face in chainFaces){
            if(face==landingFace)continue;
            var pos=Map(face.rectTransform);
            var copy=Box("Chain "+index,pos.x,pos.y,layout.width,layout.width*2,Color.white,face.sprite).rectTransform;
            copy.localRotation=face.rectTransform.localRotation;
            layout.pieces[index]=copy;
            layout.offsets[index++]=pos-layout.end;
        }
        return layout;
    }

    void FinishOrDraw(bool left,bool placed)
    {
        if(!Animations || !placed || Game.Board.Count==0 || gameSettings || chatPanel || home || friendsOpen || error!=null){
            Draw();
            return;
        }
        landingIndex=left?0:Game.Board.Count-1;
        int seat=int.Parse(Game.Board[landingIndex].ownerId);
        winningSeat=seat;
        int style=seat==0?equipped:multiplayer?seatEffects[seat]:0;
        finishing=placed && Game.Finished && Game.Winner==seat && Game.Count(seat)==0;
        landingFace=null;
        Draw();
        if(!finishing || !landingFace){
            finishing=false;
            if(placed) PlaySfx(Game.Finished && Game.Winner==0 ? DominoSfxKind.Win : DominoSfxKind.Place);
            return;
        }
        PlaySfx(seat==0 ? DominoSfxKind.Win : DominoSfxKind.Slam);
        StartCoroutine(Slam(style,seat==0?"DOMINO!":Names[seat].ToUpperInvariant()+"  WINS"));
    }

    void Preview(int style)
    {
        if(finishing)return;
        finishing=true;
        Draw();
        Label(FxNames[style]+"   /   "+new[]{"Sky dive","Lightning strike","Comet drop","Table break","Raise the Roof"}[style],0,h*.5f-60,800,33,Mint,true);
        for(int i=0;i<3;i++){
            var sample=Box("Sample chain",(i-1.5f)*178+21.5f,-72,86,172,Color.white,art.Face(i+1,i+2,themes[0]));
            chainFaces.Add(sample);
            sample.rectTransform.localRotation=Quaternion.Euler(0,0,90);
        }
        landingFace=Box("Preview tile",245.5f,-72,86,172,Color.white,art.Face(4,4,themes[0]));
        chainFaces.Add(landingFace);
        StartCoroutine(Slam(style,"DOMINO!"));
    }

    IEnumerator Slam(int style,string headline)
    {
        if(style==RoofId){
            yield return RaiseTheRoof(headline);
            yield break;
        }
        if(style==SuperSlamId){
            yield return SuperSlam(headline);
            yield break;
        }
        var stage=root;
        var tile=landingFace.rectTransform;
        var end=tile.anchoredPosition;
        float angle=Mathf.DeltaAngle(0,tile.localEulerAngles.z);
        float flight=style==0?1.95f:1.12f;
        float altitude=Mathf.Max(end.y+80,Mathf.Min(h*.5f-158,330));
        float direction=end.x<0?-1:1;
        float exitX=Mathf.Clamp(end.x-415,-w*.31f,w*.25f);
        var exit=new Vector2(exitX,altitude-54);
        var veil=Box("Focus",0,0,w+50,h+50,Shade);
        veil.raycastTarget=true;
        var burst=Node("Impact",end.x,end.y,w*2,h*2).gameObject.AddComponent<DominoImpact>();
        burst.raycastTarget=false;
        var drop=Node("Airborne",0,0,w,h).gameObject.AddComponent<DominoDrop>();
        drop.raycastTarget=false;
        var winner=Character(WinnerLook,0,0,168);
        drop.customJumper=winner!=null;
        tile.SetAsLastSibling();
        float titleY=showroom ? -253 : -h*.5f+265;
        var banner=Box("Winner",0,titleY,550,90,Dark);
        var title=Label(headline,0,titleY,530,54,DominoImpact.Accent(style),true);
        title.enableAutoSizing=true;
        for(float clock=0;clock<flight+1.45f;clock+=Time.deltaTime){
            if(!stage || stage!=root || !tile)break;
            float t=clock-flight;
            float u=Mathf.Clamp01((clock-(style==0?.8f:0))/(flight-(style==0?.8f:0)));
            float arc=Mathf.Sin(Mathf.PI*u);
            float punch=Mathf.Clamp01(1-t*5);
            float zoom=style==0?Mathf.SmoothStep(.32f,1,Mathf.Clamp01(u*2)):1;
            float speed=(w*.5f+exitX+210)/.8f;
            var plane=new Vector2(exitX+52+(clock-.8f)*speed,altitude);
            var origin=style==0?exit:new Vector2(style==1?end.x:-direction*w*.38f,h*.5f+130);
            var pos=Vector2.Lerp(origin,end,u*u);
            if(style==0)pos.x=Mathf.Lerp(origin.x,end.x,1-(1-u)*(1-u));
            tile.gameObject.SetActive(style!=0 || u>0);
            tile.anchoredPosition=pos;
            float scale=t<0 ? zoom*(1+arc*(style==0?.38f:1.3f)) : 1+.21f*punch*Mathf.Sin(44*t);
            tile.localScale=Vector3.one*scale;
            tile.localRotation=Quaternion.Euler(0,0,angle*u-arc*(style==2?160:12));
            float radius=tile.rect.height*.5f*scale;
            var grip=pos+(Vector2)(tile.localRotation*Vector3.up)*radius;
            drop.Sample(style,plane,style==0?grip:pos,end,u,t,zoom);
            if(winner){
                bool flying=style==0 && t<0;
                var player=winner.rectTransform;
                player.anchoredPosition=flying?grip+Vector2.up*68*zoom:new Vector2(-345,titleY+12+14*Mathf.Abs(Mathf.Sin(t*9)));
                player.localScale=Vector3.one*(flying?(u>0?zoom:0):Mathf.Clamp01(t*6));
                winner.Cheer(flying?.5f:Mathf.Abs(Mathf.Sin(t*6)));
            }
            veil.color=new Color(0,.025f,.06f,.52f*Mathf.Clamp01(Mathf.Min(clock*6,1-t*1.55f)));
            if(t>=0)stage.anchoredPosition=new Vector2(Mathf.Sin(t*109),Mathf.Cos(t*82))*punch*10;
            burst.Sample(style,t);
            float pop=Mathf.Clamp01(t*6)*Mathf.Clamp01((1.4f-t)*5);
            banner.rectTransform.localScale=title.rectTransform.localScale=Vector3.one*(pop*(1+.13f*Mathf.Sin(18*t)*Mathf.Exp(-4*t)));
            yield return null;
        }
        finishing=false;
        landingFace=null;
        Draw();
    }

    readonly int[] savedSeats={0,1,2,3};
    int coins, rubies, reward, bonus, confirm=-1, walletVersion;
    int[] prices=new int[FxNames.Length];
    bool[] owned={true,false,false,true,true};
    bool loading, walletReady;
    string notice;
    RubyStore store;
    int packAmount=60;

    void ConfigureStore(Newtonsoft.Json.Linq.JObject state)
    {
        packAmount=(int)state["pack"]["amount"];
        if (!Session.SignedIn || !Session.Secure || store!=null || Application.isEditor) return;
        string platform=Application.platform==RuntimePlatform.Android ? "google" :
            Application.platform==RuntimePlatform.IPhonePlayer ? "apple" : null;
        if (platform==null || System.Array.IndexOf(state["stores"].ToObject<string[]>(),platform)<0) return;
        store=new RubyStore(Session,platform,(string)state["account"],(string)state["pack"]["id"],
            (message,refresh)=>{
                if (refresh) { Wallet(); return; }
                notice=message;
                if ((showroom || editing>=0) && !finishing) Draw();
            });
        store.Connect();
    }

    void BuyRubies()
    {
        confirm=-1;
        if (Session?.SignedIn!=true)
            notice="Sign in to buy Rubies so purchases stay linked to your account.";
        else if (store?.Price==null)
            notice="Mobile checkout requires a connected Google Play or Apple storefront.";
        else if (!store.Busy) store.Buy();
        Draw();
    }

    string Currency(int id) => (string)effects[id]["currency"];

    async void Wallet(string action=null,int id=0)
    {
        if (Session==null || loading) return;
        var source=Session;
        long priorDay=schedule==null?0:dailyResetAt;
        var previous=(int[])savedSeats.Clone();
        int request=++walletVersion;
        loading=true;
        notice=null;
        confirm=-1;
        if ((home || showroom || editing>=0) && !finishing) Draw();
        try
        {
            var quote=action=="buyTheme"?sets[id]:action=="buy"?effects[id]:null;
            var state=await source.Finishers(action,id,action=="themes"?practiceSeats:null,quote as Newtonsoft.Json.Linq.JObject);
            if (!this || source!=Session || request!=walletVersion) return;
            ReadCharacter(state);
            themePrices=state["themePrices"].ToObject<int[]>();
            unlocked=state["themes"].ToObject<int[]>();
            sets=(Newtonsoft.Json.Linq.JArray)state["catalog"]["themes"];
            effects=(Newtonsoft.Json.Linq.JArray)state["catalog"]["effects"];
            for(int i=0;i<sets.Count;i++) DominoArt.Titles[i]=(string)sets[i]["name"];
            for(int i=0;i<effects.Count;i++) FxNames[i]=(string)effects[i]["name"];
            var saved=state["seatThemes"]?.ToObject<int[]>();
            for(int i=0;i<4;i++) {
                int slot=saved!=null && saved.Length==4 ? saved[i] : i;
                practiceSeats[i]=Owns(slot) && Visible(sets,slot) ? slot : 0;
                if(i==0 || !multiplayer)themes[i]=practiceSeats[i];
            }
            practiceSeats.CopyTo(savedSeats,0);
            schedule=state["catalog"]["dailyCoins"].ToObject<int[]>();
            var daily=state["daily"];
            day=(int)daily["index"];
            claimed=(bool)daily["claimed"];
            claimValue=(int)daily["amount"];
            dailyResetAt=(long)daily["resetAt"];
            if(claimed) dailyPopup=false;
            resetTime=Time.realtimeSinceStartupAsDouble+System.Math.Max(1,((long)daily["resetAt"]-(long)daily["serverTime"])/1000.0);
            coins=(int)state["coins"];
            rubies=(int)state["rubies"];
            prices=state["prices"].ToObject<int[]>();
            reward=(int)state["roundReward"];
            bonus=(int)state["winBonus"];
            equipped=(int)state["equipped"];
            owned=new bool[FxNames.Length];
            foreach (int item in state["owned"].ToObject<int[]>()) owned[item]=true;
            walletReady=true;
            ConfigureStore(state);
            DailyNotice(action,priorDay);
            if (action=="buyTheme")
            {
                notice=DominoArt.Titles[id]+" unlocked. Select a seat to use it.";
                previewTheme=-1;

            }
            else if(action=="themes") notice="Tiles saved to your profile.";
            else if(action=="daily") notice=null;
            else if(action!=null) notice=FxNames[id]+" equipped";
        }
        catch (System.Exception)
        {
            walletReady=false;
            if(action=="daily" && !dailyPopup)ShowToast("Reward unconfirmed   /   Retry on Home",false);
            if(action=="themes") {
                previous.CopyTo(practiceSeats,0);
                for(int i=0;i<(multiplayer?1:4);i++)themes[i]=previous[i];
            }
            notice="Could not refresh inventory. Reopen FX to retry.";
        }
        finally
        {
            if (this && request==walletVersion)
            {
                loading=false;
                if (!finishing) Draw();
            }
        }
    }

    void ShopAction(int id)
    {
        if (loading || Session==null || !walletReady || equipped==id) return;
        if (owned[id]) { Wallet("equip",id); return; }
        notice=null;
        confirm=id;
        Draw();
    }

    void ShowFx()
    {
        for(int i=0;i<SuperSlamId;i++)
        {
            if(!Visible(effects,i)) continue;
            int id=i;
            float x=(i-1)*270;
            var color=DominoImpact.Accent(i);
            Box("Finish",x,24,250,365,new Color32(21,64,68,255));
            Label(FxNames[i],x,164,246,32,color,true);
            var sample=Node("Effect sample",x,65,1100,820).gameObject.AddComponent<DominoImpact>();
            sample.raycastTarget=false;
            sample.rectTransform.localScale=Vector3.one*.205f;
            sample.Sample(i,i==0 ? .46f : i==1 ? .21f : .33f);
            var face=Box("Preview face",x,65,38,76,Color.white,art.Face(4,4,themes[0]));
            face.rectTransform.localRotation=Quaternion.Euler(0,0,-15);
            HomeButton("Preview",x,-35,220,color,Dark,()=>Preview(id));
            bool canAct=Session!=null && walletReady && !loading && equipped!=i;
            string text=i==equipped ? "Equipped" : Session==null ? "Preview only" :
                !walletReady ? "..." : owned[i] ? "Equip" : "Buy   "+prices[i]+" "+Currency(i);
            if (canAct) Click(Box("Unlock "+id,x,-107,222,54,owned[i] ? Mint : Gold),()=>ShopAction(id));
            Label(text,x,-107,220,22,canAct ? Dark : Mint,true);
        }
        for(int i=SuperSlamId;i<=RoofId;i++){
            if(!Visible(effects,i)) continue;
            int id=i;
            float x=i==SuperSlamId?-205:205;
            bool available=Session!=null && walletReady && !loading;
            bool active=equipped==id;
            string actionLabel=active?"Equipped":!available?(prices[id]>0?prices[id]+" "+Currency(id):"Free"):
                owned[id]?"Equip":prices[id]+" "+Currency(id);
            HomeButton(FxNames[id],x-78,-202,236,Gold,Dark,()=>Preview(id));
            HomeButton(actionLabel,x+123,-202,148,active?Velvet:owned[id]?Mint:Gold,
                active?Paper:Dark,available && !active?()=>ShopAction(id):null);
        }
        if(notice!=null)Label(notice,0,215,840,20,Mint);
        Click(Box("Buy Rubies",156,-279,364,64,new Color32(167,29,75,255)),BuyRubies);
        Label(store?.Price==null ? "Ruby info" : store.Busy ? "Pending..." : packAmount+" Rubies  /  "+store.Price,
            156,-279,352,24,Paper,true);
        ActionButton(home?"Home":"To table",-189,-279,()=>{showroom=false; confirm=-1; nextMove=Time.unscaledTime+.7f; Draw();});
    }
}
