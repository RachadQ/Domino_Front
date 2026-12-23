using UnityEngine;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;

public sealed partial class LocalDominoTable
{
    CanvasGroup toast;
    float toastStart;
    bool turnToast;
    string notifiedRoom;
    int notifiedRound=-1, notifiedTiles=-1;
    readonly Queue<string> pendingToasts=new Queue<string>();

    void ClearToast()
    {
        if(toast){
            toast.gameObject.SetActive(false);
            Destroy(toast.gameObject);
            toast=null;
        }
        turnToast=false;
    }

    void Notify(string message)
    {
        if(!pendingToasts.Contains(message) && pendingToasts.Count<4)
            pendingToasts.Enqueue(message);
    }

    void DailyNotice(string action,long previousReset)
    {
        if(Session?.SignedIn!=true)return;
        if(action=="daily" && claimed)
            Notify("Daily reward collected   +"+claimValue+" Coins");
        else if(home && !claimed && previousReset>0 && dailyResetAt>previousReset && Session.DailyReminders)
            Notify("Daily reward ready   "+claimValue+" Coins");
    }

    void FriendNotice(JObject before,JObject after)
    {
        if(before==null)return;
        var previous=new HashSet<string>();
        foreach(var entry in before["entries"]){
            if((bool?)entry["invited"]==true)previous.Add("invite:"+entry["code"]);
            if((string)entry["status"]=="request")previous.Add("request:"+entry["code"]);
        }
        foreach(var entry in after["entries"]){
            if((bool?)entry["invited"]==true && !previous.Contains("invite:"+entry["code"]))
                Notify("New room invite   /   Open Friends");
            if((string)entry["status"]=="request" && !previous.Contains("request:"+entry["code"]))
                Notify("New friend request   /   Open Friends");
        }
    }

    void ShowToast(string message,bool turn)
    {
        ClearToast();
        var panel=(RectTransform)new GameObject("Toast",typeof(RectTransform)).transform;
        panel.SetParent(canvas,false);
        panel.sizeDelta=new Vector2(574,66);
        toast=panel.gameObject.AddComponent<CanvasGroup>();
        toast.blocksRaycasts=false;
        toast.interactable=false;
        var parent=counter;
        counter=panel;
        Box("Toast rim",0,0,574,66,turn?Gold:Mint);
        Box("Toast fill",0,0,568,60,Dark);
        var text=Label(message,0,0,540,27,turn?Gold:Paper,true);
        text.enableAutoSizing=true;
        text.fontSizeMin=18;
        counter=parent;
        turnToast=turn;
        toastStart=Time.unscaledTime;
    }

    void LateUpdate()
    {
        if(!canvas || !root)return;
        if(accountScreen){
            ClearToast();
            pendingToasts.Clear();
            notifiedRound=-1;
            return;
        }
        bool atTable=!dealing && !home && !rooms && !waiting && !expired && !friendsOpen &&
            !HasRecap && error==null && Game!=null && !Game.Finished;
        bool mine=atTable && Game.Turn==0 && (!blitz || Time.realtimeSinceStartupAsDouble<blitzEnd);
        if(turnToast && !mine)ClearToast();
        if(mine && (notifiedRoom!=roomId || notifiedRound!=Game.Round || notifiedTiles!=Game.Board.Count)){
            notifiedRoom=roomId;
            notifiedRound=Game.Round;
            notifiedTiles=Game.Board.Count;
            PlaySfx(DominoSfxKind.Turn);
            ShowToast(Game.CanPlay(0)?"Your turn":Game.Stock>0?"Your turn   /   Draw a tile":"Your turn   /   Pass",true);
        }
        if(!toast && pendingToasts.Count>0 && !dailyPopup && !finishing && !HasRecap)
            ShowToast(pendingToasts.Dequeue(),false);
        if(!toast)return;
        float age=Time.unscaledTime-toastStart;
        if(age>=2.8f){ClearToast();return;}
        toast.alpha=Mathf.Clamp01(Mathf.Min(age/.15f,(2.8f-age)/.25f));
        var panel=(RectTransform)toast.transform;
        panel.SetAsLastSibling();
        panel.localScale=root.localScale;
        panel.anchoredPosition=Vector2.up*(h*.5f-44+18*(1-toast.alpha))*root.localScale.y;
    }
}
