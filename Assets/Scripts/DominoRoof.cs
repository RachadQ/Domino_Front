using System.Collections;
using UnityEngine;

public sealed partial class LocalDominoTable
{
    const int RoofId=4;
    static readonly float[] RoofBeats={1.5f,2.35f,3.2f,4.9f};

    IEnumerator RaiseTheRoof(string headline)
    {
        var stage=root;
        // Animate the actual end tile. Its measured pose includes bends and doubles.
        var tile=landingFace.rectTransform;
        var end=tile.anchoredPosition;
        var rotation=tile.localRotation;
        float side=end.x<0?-1:1;
        float width=tile.rect.width;
        var overlay=Box("Slam input guard",0,0,w,h,Color.clear);
        overlay.raycastTarget=true;
        var impact=Node("Roof impact",end.x,end.y,1200,1200).gameObject.AddComponent<DominoImpact>();
        impact.raycastTarget=false;
        impact.rectTransform.localScale=Vector3.one*.54f;
        var hand=SlamHand();
        tile.SetAsLastSibling();
        var thumb=Box("Thumb",0,0,56,31,WinnerLook?.Length==10?DominoCharacter.Skin(WinnerLook):new Color32(193,99,57,255)).rectTransform;
        var crowd=Node("Cheering players",0,0,1150,900).gameObject.AddComponent<DominoCrowd>();
        crowd.raycastTarget=false;
        var winner=Character(WinnerLook,0,0,204);
        var banner=Label("RAISE THE ROOF    /    "+headline,0,-h*.5f+252,840,34,Gold,true);
        banner.enableAutoSizing=true;

        var music=overlay.gameObject.AddComponent<AudioSource>();
        music.playOnAwake=false;
        music.clip=Resources.Load<AudioClip>("RaiseTheRoof");
        if(music.clip)music.Play();

        for(float clock=0;clock<9;clock+=Time.deltaTime){
            if(!stage || stage!=root || !tile)break;
            int hits=0;
            while(hits<RoofBeats.Length && clock>=RoofBeats[hits])hits++;
            float elapsed=hits==0?clock:clock-RoofBeats[hits-1];
            float until=hits==RoofBeats.Length?0:RoofBeats[hits]-clock;
            float lift=hits==0?Mathf.SmoothStep(.42f,1,clock/1.1f):Mathf.SmoothStep(0,1,(elapsed-.12f)/.44f);
            lift*=1-Mathf.Pow(1-Mathf.Clamp01(until/.28f),3);
            float release=Mathf.SmoothStep(0,1,(clock-5.05f)/.48f);
            var raised=new Vector2(end.x*.59f,Mathf.Min(h*.5f-138,end.y+(hits==3?295:213)));
            tile.anchoredPosition=Vector2.Lerp(end,raised,lift);
            tile.localRotation=Quaternion.Slerp(rotation,Quaternion.Euler(0,0,side*(hits%2==0?-19:18)),lift);
            float grip=Mathf.Lerp(width/86f,1.23f,lift);
            tile.localScale=Vector3.one*(grip*86/width);
            if(lift==0)tile.localScale=Vector3.one;
            var wrist=tile.anchoredPosition+Vector2.right*side*release*(w*.5f+340);
            hand.anchoredPosition=wrist;
            hand.localScale=new Vector3(side,1,1)*grip;
            hand.localRotation=Quaternion.Euler(0,0,side*lift*10);
            thumb.anchoredPosition=wrist+new Vector2(54*side,18)*grip;
            thumb.localRotation=Quaternion.Euler(0,0,-side*26);
            thumb.localScale=Vector3.one*grip;
            impact.enabled=hits>0 && elapsed<.78f;
            if(impact.enabled)impact.Sample(0,elapsed*2);
            float fade=Mathf.SmoothStep(0,1,(9-clock)/.4f);
            float cheer=Mathf.SmoothStep(0,1,(clock-1.5f)/.44f)*fade;
            crowd.rectTransform.localScale=Vector3.one*.44f;
            crowd.rectTransform.anchoredPosition=Vector2.up*(-h*.5f-155+cheer*199);
            crowd.Sample(clock-1.5f);
            if(winner){
                float jump=Mathf.Abs(Mathf.Sin((clock-1.5f)*Mathf.PI/.425f));
                winner.rectTransform.anchoredPosition=new Vector2(0,-h*.5f+93+22*jump);
                winner.rectTransform.localScale=Vector3.one*cheer;
                winner.Cheer(jump);
            }
            banner.rectTransform.localScale=Vector3.one*Mathf.SmoothStep(0,1,(clock-5)/.38f)*fade;

            yield return null;
        }
        finishing=false;
        landingFace=null;
        Draw();
    }
}
