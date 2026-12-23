using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Image=UnityEngine.UI.Image;

public sealed partial class LocalDominoTable
{
    bool dealing;
    float dealStart;
    CutthroatMatch lastLocalDeal;
    readonly Dictionary<string,int> dealtRounds=new Dictionary<string,int>();

    void CheckDeal()
    {
        if(Game==null || Game.Finished || Game.Board.Count>0 || !Animations){
            dealing=false;
            return;
        }
        if(Session==null){
            if(lastLocalDeal==Game && lastOfflineRound==Game.Round)return;
            lastLocalDeal=Game;
            lastOfflineRound=Game.Round;
        }else{
            if(roomId==null || (dealtRounds.TryGetValue(roomId,out var round) && round>=Game.Round))return;
            dealtRounds[roomId]=Game.Round;
        }
        int total=Game.Stock;
        for(int seat=0;seat<Game.Seats;seat++)total+=Game.Count(seat);
        if(total!=28){dealing=false;return;}
        dealing=true;
        dealStart=Time.unscaledTime;
    }
    int lastOfflineRound;

    IEnumerator DealTiles(float span)
    {
        var stage=root;
        var match=Game;
        int seats=match.Seats;
        int dealt=28-match.Stock;
        var backs=new Image[28];
        var seatFor=new int[28];
        var slotFor=new int[28];
        var targets=new Vector2[28];
        var widths=new float[28];
        int n=0;
        for(int j=0;n<dealt;j++){
            for(int seat=0;seat<seats;seat++){
                int count=match.Count(seat);
                if(j>=count)continue;
                seatFor[n]=seat;
                slotFor[n]=j;
                float size=seat==0?Mathf.Min(74,(w-54)/count-6):Mathf.Min(34,(span-44)/Mathf.Max(7,count)-4);
                float step=seat==0?Mathf.Min(94,(w-54)/count):size+4;
                float x=seat==0?0:(seat-seats*.5f)*span;
                targets[n]=new Vector2(x+(j-(count-1)*.5f)*step,seat==0?-h/2+87:h/2-181);
                widths[n++]=size;
            }
        }
        for(int i=dealt;i<28;i++){
            targets[i]=new Vector2(-w*.5f+84+(i-dealt)*1.6f,22+(i-dealt)*1.4f);
            widths[i]=38;
        }
        for(int i=0;i<28;i++)backs[i]=Box("Deal "+i,0,0,36,72,Color.white,art.Back(0));
        var status=Label("Shuffling",0,-h/2+242,640,25,Gold,true);
        var guard=Box("Deal input",0,0,w,h,Color.clear);
        guard.raycastTarget=true;
        // Deck identities never leave the server. Only the viewer flips their rack.
        while(stage && root==stage && dealing){
            float time=Time.unscaledTime-dealStart;
            if(time>=2.9f)break;
            status.text=time<1.08f?"Shuffling":"Dealing";
            for(int i=0;i<28;i++){
                var image=backs[i];
                var rt=image.rectTransform;
                int slot=(i*11+match.Round)%28;
                var grid=new Vector2((slot%7-3)*52,16+(slot/7-1.5f)*78);
                float mix=Mathf.Clamp01(time/1.08f);
                float phase=i*2.4f+mix*(i%2==0?6:-6);
                var scatter=new Vector2(Mathf.Cos(phase)*195,Mathf.Sin(phase)*90);
                var center=Vector2.Lerp(grid,scatter,Mathf.Sin(mix*Mathf.PI)*.88f);
                float start=1.08f+(i<dealt?i:dealt)*.044f;
                float u=Mathf.Clamp01((time-start)/.36f);
                float eased=u*u*(3-2*u);
                rt.anchoredPosition=Vector2.Lerp(center,targets[i],eased)+Vector2.up*(Mathf.Sin(u*Mathf.PI)*45);
                rt.localRotation=Quaternion.Euler(0,0,(Mathf.Sin(mix*Mathf.PI)*130*Mathf.Cos(phase)+12*Mathf.Sin(slot))*(1-eased));
                float size=Mathf.Lerp(36,widths[i],eased);
                float flip=i<dealt && seatFor[i]==0?Mathf.Clamp01((time-start-.32f)/.15f):0;
                rt.sizeDelta=new Vector2(size*Mathf.Abs(1-2*flip),size*2);
                if(flip>.5f){
                    var tile=match.Hands[0][slotFor[i]];
                    image.sprite=art.Face(tile.left,tile.right,themes[0]);
                }else if(u>.5f && i<dealt)image.sprite=art.Back(themes[seatFor[i]]);
            }
            yield return null;
        }
        if(!stage || stage!=root || !dealing)yield break;
        dealing=false;
        nextMove=Time.unscaledTime+.4f;
        Draw();
    }
}
