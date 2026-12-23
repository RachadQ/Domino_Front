using System.Collections;
using UnityEngine;

public sealed partial class LocalDominoTable
{
    const int SuperSlamId=3;

    RectTransform SlamHand()
    {
        var hand=Node("Slam hand",0,0,0,0);
        var parent=counter;
        counter=hand;
        Color skin=new Color32(170,82,44,255), shade=new Color32(107,43,30,255),
            light=new Color32(224,128,67,255), ink=new Color32(41,22,26,255);
        if(WinnerLook?.Length==10){
            skin=DominoCharacter.Skin(WinnerLook);
            shade=Color.Lerp(skin,ink,.35f);
            light=Color.Lerp(skin,Color.white,.18f);
        }
        void Part(string id,float x,float y,float width,float height,Color c,float angle=0){
            var part=Box(id,x,y,width,height,c).rectTransform;
            part.localRotation=Quaternion.Euler(0,0,angle);
        }
        Part("Arm outline",626,-194,1090,145,ink,-20);
        Part("Arm",626,-194,1080,131,skin,-20);
        Part("Arm shade",628,-230,1080,44,shade,-20);
        Part("Wristband",222,-43,85,154,Dark,-20);
        Part("Trim",194,-33,10,152,Gold,-20);
        Part("Trim",250,-54,10,152,Gold,-20);
        Part("Palm outline",109,0,209,180,ink,-8);
        Part("Palm",109,0,196,166,skin,-8);
        Part("Palm shadow",108,-51,151,61,shade,-8);
        for(int i=0;i<4;i++){
            float x=15+7*Mathf.Abs(1-i), y=62-i*41;
            Part("Finger outline",x,y,157-i*9,52,ink,5);
            Part("Finger",x,y+1,147-i*9,43,skin,5);
            Part("Knuckle",x+41,y+9,36,11,light,5);
        }
        counter=parent;
        return hand;
    }

    IEnumerator SuperSlam(string headline)
    {
        var stage=root;
        var shade=Box("Slam backdrop",0,0,w+40,h+40,new Color32(5,18,26,255));
        shade.raycastTarget=true;
        var scene=Node("Super Slam",0,0,1100,780);
        var parent=counter;
        counter=scene;
        float fit=Mathf.Min(w/1100,h/780);
        var table=Node("Breakaway table",0,0,2200,1600).gameObject.AddComponent<DominoBreak>();
        table.raycastTarget=false;
        var board=FrameChain(0,690,320);
        table.contact=board.end;
        var hand=SlamHand();
        var tile=Box("Winning domino",0,0,86,172,Color.white,landingFace.sprite).rectTransform;
        var thumb=Node("Grip",0,0,0,0);
        counter=thumb;
        Box("Thumb outline",70,45,101,51,new Color32(70,27,20,255)).rectTransform.localRotation=Quaternion.Euler(0,0,-32);
        Box("Thumb",70,46,94,43,WinnerLook?.Length==10?DominoCharacter.Skin(WinnerLook):new Color32(196,94,47,255)).rectTransform.localRotation=Quaternion.Euler(0,0,-32);
        Box("Nail",42,62,29,26,new Color32(247,168,107,255)).rectTransform.localRotation=Quaternion.Euler(0,0,-32);
        counter=scene;
        var title=Label("SUPER SLAM",0,-190,1000,97,Gold,true);
        var result=Label(headline,0,-282,980,38,Paper,true);
        var winner=Character(WinnerLook,-365,-150,246);
        var flash=Box("Impact flash",0,0,5000,5000,Color.white);
        counter=parent;
        float ease(float x)=>Mathf.SmoothStep(0,1,x);
        for(float clock=0;clock<5;clock+=Time.deltaTime)
        {
            if(!stage || root!=stage)break;
            float t=clock-2.32f;
            float pull=ease((clock-.44f)/1.47f);
            float hit=Mathf.Pow(Mathf.Clamp01((t+.41f)/.41f),3);
            float enter=ease(clock/.78f);
            float recoil=ease((t-.09f)/.48f);
            float punch=Mathf.Exp(-Mathf.Max(t,0)*6);
            float fade=ease((5-clock)/.38f);
            float shake=t<0?0:punch*31;
            scene.localScale=Vector3.one*fit*(.91f+.09f*enter+.14f*pull*(1-hit)+.09f*shake/31);
            scene.anchoredPosition=new Vector2(Mathf.Sin(t*99),Mathf.Cos(t*77))*shake*fit;
            table.Sample(t);
            var pos=Vector2.Lerp(new Vector2(820,-120),new Vector2(28,-26),enter);
            pos=Vector2.Lerp(pos+new Vector2(115,130)*pull,board.end,hit);
            float size=(.78f+pull*.96f)*(1-hit)+hit;
            float angle=Mathf.Lerp(-18+pull*42,board.angle,hit);
            if(t>=0)size+=.19f*punch*Mathf.Sin(36*t)+.34f*ease((t-.35f)/.9f);
            tile.anchoredPosition=Vector2.Lerp(pos,Vector2.up*40,ease((t-.18f)/.8f));
            tile.localScale=Vector3.one*size*Mathf.Lerp(1,board.width/86f,hit*(1-ease((t-.18f)/.8f)));
            if(t>0)for(int i=0;i<board.pieces.Length;i++){
                var offset=board.offsets[i];
                var piece=board.pieces[i];
                var velocity=offset.normalized*480+new Vector2(0,370+80*(i%4));
                piece.anchoredPosition=board.end+offset+velocity*t+Vector2.down*(740*t*t);
                piece.Rotate(0,0,(i%2==0?1:-1)*Time.deltaTime*410);
            }
            tile.localRotation=Quaternion.Euler(0,0,angle);
            hand.anchoredPosition=thumb.anchoredPosition=pos+new Vector2(1350,275)*recoil;
            hand.localRotation=thumb.localRotation=tile.localRotation;
            hand.localScale=thumb.localScale=Vector3.one*size;
            flash.color=new Color(1,.94f,.66f,t<0?0:.84f*Mathf.Clamp01(1-t*7));
            float pop=ease((t-.32f)/.29f);
            if(winner){
                winner.rectTransform.localScale=Vector3.one*pop;
                winner.Cheer(Mathf.Abs(Mathf.Sin(t*6)));
            }
            title.rectTransform.localScale=Vector3.one*pop*(1+.16f*Mathf.Sin((t-.32f)*18)*punch*5);
            result.rectTransform.localScale=Vector3.one*ease((t-.63f)/.26f);
            if(clock>4.62f){
                scene.localScale*=fade;
                shade.color=new Color(.02f,.07f,.1f,fade);
            }
            yield return null;
        }
        finishing=false;
        landingFace=null;
        Draw();
    }
}
