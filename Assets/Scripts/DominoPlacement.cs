using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Image = UnityEngine.UI.Image;

public sealed partial class LocalDominoTable
{
    sealed class Destination
    {
        public bool left;
        public RectTransform hit;
        public Image glow;
    }

    readonly List<Destination> destinations=new List<Destination>(2);
    Image dragFace;
    int dragPointer;
    bool movingToDragLayer;
    static readonly Color LightUp=new Color32(95,255,200,255);

    bool CanPlace(Domino tile,bool left)
    {
        return tile!=null && Game!=null && !Game.Finished && Game.Turn==0 &&
            Game.Hands[0].Contains(tile) && Game.Fits(tile,left);
    }

    void Place(bool left)
    {
        if(dragFace || !CanPlace(selected,left) || Session?.Busy==true)return;
        var tile=selected;
        selected=null;
        Play(tile,left);
    }

    void Target(float x,float y,bool left,int direction,float inset,bool opening=false)
    {
        string name=opening?"Opening":left?"Left end":"Right end";
        string value=opening?"Place here":(left?Game.Left:Game.Right).ToString();
        bool valid=CanPlace(selected,left);
        float width=opening?200:60;
        Image glow=null;
        if(valid){
            glow=Box("Glow "+name,x,y,opening?390:161,156,LightUp,art.Glow);
            Box("Rim "+name,x,y,width+8,65,Color.white);
        }
        Box("Pip "+name,x,y,width,57,valid?LightUp:Dark);
        Label(value,x,y,width,opening?29:32,valid?Dark:Mint,true);
        if(!valid)return;

        // Include the exposed pip half. A lone tile splits exactly at its center.
        var hit=Box(name,x-direction*inset*.5f,y,opening?240:78+inset,100,Color.clear);
        destinations.Add(new Destination{left=left,hit=hit.rectTransform,glow=glow});
        Click(hit,()=>Place(left));
    }

    static void Listen(EventTrigger trigger,EventTriggerType type,System.Action<PointerEventData> callback)
    {
        var entry=new EventTrigger.Entry{eventID=type};
        entry.callback.AddListener(data=>callback((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    void BindHand(Image face,Domino tile)
    {
        Click(face,()=>{
            if(dragFace || Session?.Busy==true)return;
            selected=selected==tile?null:tile;
            Draw();
        });
        var trigger=face.gameObject.AddComponent<EventTrigger>();
        Listen(trigger,EventTriggerType.BeginDrag,e=>{
            e.eligibleForClick=false;
            if(dragFace || e.button!=PointerEventData.InputButton.Left ||
                (!CanPlace(tile,true) && !CanPlace(tile,false)))return;
            selected=tile;
            dragPointer=e.pointerId;
            dragFace=face;
            // Preserve the pointer's original object when the rack redraws.
            face.transform.SetParent(canvas,false);
            movingToDragLayer=true;
            Draw();
            movingToDragLayer=false;
            face.transform.SetParent(root,false);
            face.raycastTarget=false;
            FollowPointer(e);
        });
        Listen(trigger,EventTriggerType.Drag,e=>{
            if(dragFace==face && dragPointer==e.pointerId) FollowPointer(e);
        });
        Listen(trigger,EventTriggerType.EndDrag,e=>{
            if(dragFace!=face || dragPointer!=e.pointerId)return;
            var target=FollowPointer(e);
            dragFace=null;
            if(target!=null && CanPlace(tile,target.left) && Session?.Busy!=true){
                Place(target.left);
                if(Session!=null)Draw();
            }else{
                selected=null;
                Draw();
            }
        });
    }

    Destination FollowPointer(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,e.position,e.pressEventCamera,out var local);
        Destination nearest=null;
        float best=float.MaxValue;
        foreach(var target in destinations){
            var delta=local-target.hit.anchoredPosition;
            var area=target.hit.rect;
            if(Mathf.Abs(delta.x)>area.width*.5f+12 || Mathf.Abs(delta.y)>area.height*.5f+16)continue;
            if(delta.sqrMagnitude<best){nearest=target;best=delta.sqrMagnitude;}
        }
        foreach(var target in destinations)
            target.glow.rectTransform.localScale=Vector3.one*(target==nearest?1.28f:1f);
        dragFace.rectTransform.anchoredPosition=local+Vector2.up*56;
        dragFace.rectTransform.localScale=Vector3.one*.87f;
        dragFace.color=new Color(1,1,1,nearest==null?.93f:.65f);
        return nearest;
    }
}
