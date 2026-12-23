using UnityEngine;
using UnityEngine.UI;

public sealed partial class LocalDominoTable
{
    bool home,claimed;
    int[] schedule;
    int day, claimValue;
    double resetTime;
    bool dailyPopup;
    long dailyResetAt;

    void DismissDaily()
    {
        if(loading)return;
        dailyPopup=false;
        Draw();
    }

    void DailyPopup()
    {
        // Disable keyboard navigation on the home buttons behind the dialog.
        counter.gameObject.AddComponent<CanvasGroup>().interactable=false;
        counter=null;
        Box("Daily shade",0,0,w,h,new Color(0,0,0,.72f)).raycastTarget=true;
        Box("Daily rim",0,0,804,534,Brass);
        Box("Daily sign-in",0,0,796,526,Dark);
        Label("Daily sign-in",0,196,740,42,Paper,true);
        Label("Day "+(day+1)+" of "+schedule.Length,0,133,740,26,Mint,true);
        Box("Coin rim",0,40,114,114,Brass);
        Box("Coin face",0,44,100,100,Gold);
        Label("C",0,44,94,62,Oak,true);
        Label("+"+claimValue+" Coins",0,-60,720,46,Gold,true);
        Label(!walletReady && !loading?"Could not confirm your reward. Retry to check.":"Claim before midnight UTC",0,-119,740,23,Mint);
        HomeButton("Later",-164,-194,244,Velvet,Paper,loading?null:DismissDaily);
        HomeButton(loading?"Please wait":walletReady?"Claim reward":"Retry",132,-194,300,Gold,Dark,loading?null:()=>Wallet(walletReady?"daily":null));
    }

    void GoHome()
    {
        if(Session==null || Session.Busy || loading)return;
        home=true;
        rooms=showroom=false;
        editing=previewTheme=confirm=-1;
        roomHint=null;
        selected=null;
        Wallet();
    }

    void HomeButton(string title,float x,float y,float width,Color fill,Color ink,UnityEngine.Events.UnityAction action)
    {
        var button=Box(title,x,y,width,64,fill);
        if(action!=null) Click(button,action);
        Label(title,x,y,width-12,25,ink,true);
    }

    void HomeScreen()
    {
        if(helpOpen){HelpScreen();return;}
        if(inboxOpen){InboxScreen();return;}
        if(profileOpen){ProfileScreen();return;}
        counter=Node("Home screen",0,0,1200,780);
        counter.localScale=Vector3.one*Mathf.Min(w/1220,h/800);
        var teal=new Color32(21,74,76,255);
        var rose=new Color32(255,154,166,255);
        Box("Header",0,335,1152,88,Dark);
        ProfileHeader();

        Label(walletReady?coins+" Coins":"...",-10,335,180,26,Gold,true);
        Label(walletReady?rubies+" Rubies":"...",178,335,180,26,rose,true);
        HomeButton("Rules",342,335,124,teal,Paper,OpenHelp);
        HomeButton("Settings",486,335,144,teal,Paper,OpenProfile);

        Box("Play trim",-201,92,750,350,Brass);
        Box("Play panel",-201,92,742,342,Dark);
        Label("Dominos",-346,194,395,32,Gold,true);
        Label("Cut-Throat",-346,124,404,60,Paper,true);
        bool resume=!string.IsNullOrEmpty(Session.Id) && !expired && Game?.MatchOver!=true;
        Label(waiting?"Room  /  "+seated+" of "+capacity+" seated":multiplayer && resume?"Live table  /  Round "+Game?.Round:
            resume?"Continue your table":"Solo, private or quick match",-346,61,407,23,Mint);
        for(int i=-1;i<=1;i++){
            var face=Box("Domino",9+66*i,130-17*i*i,88,176,Color.white,art.Face(i+5,i+5,themes[i+1]));
            face.rectTransform.localRotation=Quaternion.Euler(0,0,-24*i);
        }
        HomeButton(resume?"Resume":"Practice",-465,-13,166,Gold,Dark,()=>{
            if(loading||Session.Busy)return;
            home=false;
            if(resume)Session.Refresh();else Session.Request("new");
            Draw();
        });
        HomeButton("My tables",-289,-13,166,teal,Paper,OpenInbox);
        HomeButton("Lobby",-113,-13,166,teal,Paper,()=>{
            if(loading||Session.Busy)return;
            home=false;rooms=true;Draw();
        });

        HomeButton(alerts>0?"Friends ("+alerts+")":"Friends",63,-13,166,alerts>0?Gold:teal,alerts>0?Dark:Paper,OpenFriends);
        Box("Shop trim",386,92,380,350,Brass);
        Box("Shop panel",386,92,372,342,Oak);
        if(!merchantPortrait)merchantPortrait=Resources.Load<Texture2D>("DominoMerchant");
        var portrait=Node("Nia",386,154,364,208).gameObject.AddComponent<RawImage>();
        portrait.texture=merchantPortrait;
        portrait.uvRect=new Rect(0,.39f,1,.39f);
        portrait.raycastTarget=false;
        HomeButton("Shop",302,-13,154,Gold,Dark,()=>{if(!loading){editing=0;Wallet();}});
        HomeButton("FX packs",479,-13,164,Dark,Paper,()=>{if(!loading){showroom=true;Wallet();}});

        if(!loading && walletReady && schedule!=null && Session.ShouldShowDaily(dailyResetAt,claimed))
            dailyPopup=true;
        if(dailyPopup){
            DailyPopup();
            return;
        }
        Box("Daily panel",0,-239,1152,270,Dark);
        Label("Daily sign-in",-400,-154,320,35,Paper,true);
        Label(!Session.SignedIn?"Sign in to collect Coins":claimed?"Collected  /  +"+claimValue+" Coins":"Resets at midnight UTC",
            29,-154,460,23,Mint);
        if(!walletReady || schedule==null){
            Label(loading?"Loading your collection...":"Unable to load your collection.",0,-260,800,26,Paper);
            if(!loading)HomeButton("Retry",422,-154,244,Gold,Dark,()=>Wallet());
            return;
        }
        for(int i=0;i<schedule.Length;i++){
            float x=(i-3)*155;
            bool current=i==day && Session.SignedIn;
            bool done=Session.SignedIn && (i<day || current && claimed);
            Box("Reward "+i,x,-271,141,137,current?Gold:teal);
            Label(done?"Claimed":"Day "+(i+1),x,-239,137,21,current?Dark:Mint,true);
            Label("+"+(current && claimed?claimValue:schedule[i]),x,-281,130,36,current?Dark:Gold,true);
            Label("Coins",x,-319,130,17,current?Dark:Paper);
        }
        if(!Session.SignedIn)HomeButton("Sign in",422,-154,244,Gold,Dark,SwitchPlayer);
        else if(claimed)HomeButton("Claimed",422,-154,244,teal,Mint,null);
        else HomeButton(loading?"Please wait":"Claim "+claimValue+" Coins",422,-154,244,Gold,Dark,()=>Wallet("daily"));
    }
}
