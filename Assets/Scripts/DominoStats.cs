using Newtonsoft.Json.Linq;
using TMPro;

public sealed partial class LocalDominoTable
{
    bool statsOpen,statsFailed;
    int statsRequest,statsMode;
    JObject profileStats;
    static readonly string[] StatKeys={"all","quick","blitz","solo","private2","private3","private4"};
    static readonly string[] StatTitles={"All modes","Quick Match","Blitz","Solo","Private   /   2 players","Private   /   3 players","Private   /   4 players"};

    async void OpenStats()
    {
        var source=Session;
        int request=++statsRequest;
        statsOpen=true;
        statsFailed=false;
        statsMode=0;
        profileStats=null;
        Draw();
        JObject result=null;
        try { result=await source.ProfileStats(); }
        catch(System.Exception e){UnityEngine.Debug.LogWarning("Profile stats unavailable: "+e.GetType().Name);}
        if(!this || request!=statsRequest || source!=Session || !profileOpen)return;
        statsFailed=result?["modes"]==null || !(result["leaders"] is JArray);
        profileStats=result;
        Draw();
    }

    void StatsScreen()
    {
        Box("Stats rim",0,0,846,766,Brass);
        Box("Stats panel",0,0,838,758,Dark);
        Label("My stats",-265,316,245,37,Gold,true);
        HomeButton("Back",302,316,162,Mint,Dark,CloseProfile);
        if(statsFailed){
            Label("Could not load stats.",0,66,740,30,Paper);
            HomeButton("Retry",0,-32,214,Gold,Dark,OpenStats);
            return;
        }
        if(profileStats==null){Label("Loading stats...",0,0,730,30,Mint);return;}
        var rank=profileStats["rank"] as JObject;
        Label(!Session.SignedIn?"Sign in to rank":rank?["place"]==null?"Unranked":"Rank #"+rank["place"],50,316,315,27,Mint,true);
        HomeButton("<",-334,232,96,Velvet,Paper,()=>{statsMode=(statsMode+StatKeys.Length-1)%StatKeys.Length;Draw();});
        Label(StatTitles[statsMode],0,232,540,31,Paper,true);
        HomeButton(">",334,232,96,Velvet,Paper,()=>{statsMode=(statsMode+1)%StatKeys.Length;Draw();});
        var row=profileStats["modes"][StatKeys[statsMode]];
        string[] keys={"games","wins","losses","winRate","roundsWon","streak","bestStreak"};
        string[] titles={"Played","Wins","Losses","Win rate","Rounds won","Win streak","Best streak"};
        for(int i=0;i<keys.Length;i++){
            float x=i<4?(i-1.5f)*194:(i-5)*259;
            float y=i<4?143:47;
            float width=i<4?184:249;
            Box(titles[i],x,y,width,86,Velvet);
            Label(titles[i],x,y+20,width,21,Mint);
            Label((string)row[keys[i]]+(i==3?"%":""),x,y-15,width,32,Paper,true);
        }
        Label("Quick Match + Blitz",-173,-34,418,27,Gold,true);
        Label("Wins",161,-34,104,22,Mint,true);
        Label("Played",306,-34,144,22,Mint,true);
        int n=0;
        foreach(var leader in profileStats["leaders"]){
            float y=-82-46*n++;
            if(n%2==1)Box("Rank row",0,y,766,44,Velvet);
            Label("#"+leader["place"],-337,y,86,23,Gold,true);
            var name=Label((string)leader["name"],-98,y,377,24,Paper,true);
            name.alignment=TextAlignmentOptions.MidlineLeft;
            name.richText=false;
            name.overflowMode=TextOverflowModes.Ellipsis;
            Label((string)leader["wins"],161,y,124,24,Paper,true);
            Label((string)leader["games"],306,y,144,24,Paper);
        }
        if(n==0)Label("No ranked matches yet",0,-168,710,25,Mint);
        Label("Top 5 by match wins. Higher win rate breaks ties.",0,-331,790,21,Mint);
    }
}
