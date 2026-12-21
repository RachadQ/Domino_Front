using UnityEngine;
using Newtonsoft.Json.Linq;

public sealed partial class LocalDominoTable
{
    const int PageSize=6;
    int recapPage;
    bool savingRecap;


    bool HasRecap => Session!=null && Session.Recaps.Count>0;

    void CheckMoves(JObject state, bool returning)
    {
        if(!(state["recap"] is JObject recap))return;
        var moves=(JArray)recap["moves"];
        bool missed=returning || !Application.isFocused || editing>=0 || showroom || rooms;
        foreach(var move in moves)
            if((bool)move["mine"] && (bool)move["skip"])missed=true;
        if(missed || moves.Count>1) Session.Recaps.Add(recap.DeepClone());
        else _=Session.MarkSeen(recap);
    }

    void DrawRecap()
    {
        var recap=(JObject)Session.Recaps[0];
        var moves=(JArray)recap["moves"];
        string room=(string)recap["gameId"];
        int skips=0;
        foreach(var m in moves)if((bool)m["mine"] && (bool)m["skip"])skips++;
        int pages=(moves.Count+PageSize-1)/PageSize;
        Box("Recap trim",0,0,886,762,skips>0?Gold:Mint);
        Box("Activity",0,0,878,754,Dark);
        Label("ROOM  "+room.Substring(room.Length-6).ToUpperInvariant()+"     /     "+moves.Count+
            (moves.Count==1?" ACTION":" ACTIONS"),0,330,800,22,Mint,true);
        Box("Recap banner",0,246,814,104,skips>0?Gold:new Color32(22,79,79,255));
        Label(skips>0?"YOU WERE SKIPPED"+(skips>1?"  x"+skips:""):"Table activity",0,265,790,37,skips>0?Dark:Paper,true);
        Label(skips>0?"None of your tiles matched either open end.": "Here are the moves since your last visit.",
            0,222,792,23,skips>0?Dark:Mint);

        for(int row=0;row<PageSize;row++){
            int index=recapPage*PageSize+row;
            if(index>=moves.Count)break;
            var m=moves[index];
            bool mine=(bool)m["mine"], skip=(bool)m["skip"], highlight=mine && skip;
            float y=151-row*56;
            Box("Action "+index,0,y,814,51,highlight?Gold:new Color32(19,62,65,255));
            string actor=mine?"You":((string)m["actor"]??"Player").Replace("<","");
            if(actor.Length>16)actor=actor.Substring(0,16);
            var color=highlight?Dark:Paper;
            Label("#"+m["number"]+"   R"+m["round"],-320,y,160,20,highlight?Dark:Mint,true);
            var who=Label(actor,-112,y,235,23,color,true);
            who.enableAutoSizing=true;
            who.fontSizeMin=15;
            string detail;
            if(m["drawn"]!=null) detail="Drew "+m["drawn"]+" tiles";
            else if(skip){
                var ends=m["ends"] as JArray;
                detail=ends==null?"Skipped  /  No match":"Skipped  /  Ends "+ends[0]+" and "+ends[1];
            }else{
                var tile=m["tile"];
                detail=tile[0]+" | "+tile[1]+"     "+((string)m["side"]=="left"?"Left":"Right");
            }
            Label(detail,203,y,380,23,highlight?Dark:skip?Gold:Paper,true);
        }
        Label("Page "+(recapPage+1)+" of "+pages+((bool)recap["myTurn"]?"     /     Your turn now":""),
            0,-202,810,24,Gold,true);
        if(recapPage>0)ActionButton("Previous",-260,-294,()=>{if(!savingRecap){recapPage--;Draw();}});
        if(recapPage+1<pages)ActionButton("Next",260,-294,()=>{if(!savingRecap){recapPage++;Draw();}});
        else{
            ActionButton(savingRecap?"Saving...":Session.Recaps.Count>1?"Next room":"Continue",260,-294,()=>CloseRecap(false));
            if(home && Session.Recaps.Count==1)ActionButton("Open table",0,-294,()=>CloseRecap(true));
        }
    }

    async void CloseRecap(bool open)
    {
        if(savingRecap || Session.Busy || submitting)return;
        var source=Session;
        var recap=(JObject)source.Recaps[0];
        savingRecap=true;
        Draw();
        bool saved=await source.MarkSeen(recap);
        if(!this || Session!=source)return;
        savingRecap=false;
        source.Recaps.RemoveAt(0);
        recapPage=0;
        if(!saved) notice="Read status not saved. These moves may appear again.";
        if(open){
            home=false;
            rooms=false;
            source.Request("join",room:(string)recap["gameId"]);
        }
        Draw();
    }
}
