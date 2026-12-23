using UnityEngine;
using UnityEngine.UI;

// One small vector mesh, shared by portraits, full-body previews and finishers.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DominoCharacter : MaskableGraphic
{
    static Color C(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    static readonly Color Ink=C(0x182338),Ivory=C(0xFFF3D9),Gold=C(0xFFCD33),Green=C(0x008749),Blue=C(0x123FA1);
    static readonly Color[] Complexions={C(0x532E27),C(0x81442D),C(0xAA5F39),C(0xD9915B),C(0xEFB887),C(0xFFD6B6)};
    static readonly Color[] Hair={C(0x201923),C(0x573227),C(0xAB5032),C(0xE9B456),C(0xB9C7CE)};
    static readonly Color[] Eyes={C(0x452922),C(0x97621D),C(0x318069),C(0x377DBC)};
    public static Color Skin(int[] look)=>Complexions[look[0]];
    int[] look;
    bool portrait;
    float cheer;
    VertexHelper v;
    public void Configure(int[] values,bool head){
        raycastTarget=false;
        look=values;portrait=head;
        SetVerticesDirty();
    }
    public void Cheer(float value){cheer=value;SetVerticesDirty();}
    Vector2 P(float x,float y){
        float size=rectTransform.rect.height;
        return portrait?new Vector2(x,y-87)*size/184:new Vector2(x,y)*size/360;
    }
    void Tri(Vector2 a,Vector2 b,Vector2 c,Color col){
        int i=v.currentVertCount;
        v.AddVert(P(a.x,a.y),col,Vector2.zero);v.AddVert(P(b.x,b.y),col,Vector2.zero);v.AddVert(P(c.x,c.y),col,Vector2.zero);
        v.AddTriangle(i,i+1,i+2);
    }
    void Stroke(float x,float y,float x2,float y2,float width,Color col){
        var a=new Vector2(x,y);var b=new Vector2(x2,y2);
        var n=Vector2.Perpendicular((b-a).normalized)*width*.5f;
        Tri(a-n,a+n,b+n,col);Tri(a-n,b+n,b-n,col);
    }
    void Dot(float x,float y,float w,float h,Color col){
        Vector2 Point(int i)=>new Vector2(x+w*Mathf.Cos(i*Mathf.PI/14),y+h*Mathf.Sin(i*Mathf.PI/14));
        for(int i=0;i<28;i++)Tri(new Vector2(x,y),Point(i),Point(i+1),col);
    }
    Color Cloth(int code,Color basic)=>code==1?Blue:code==2?Green:basic;
    void Badge(int code,float x,float y,float w,float h){
        if(code==0)return;
        Stroke(x-w,y,x+w,y,2*h,code==1?Blue:Green);
        if(code==1){
            Stroke(x-w*.38f,y,x+w*.38f,y,2*h,Gold);
            Stroke(x,y-h*.68f,x,y+h*.6f,w*.077f,Ink);
            for(int k=-1;k<=1;k+=2){
                Stroke(x,y,x+w*.19f*k,y+h*.1f,w*.07f,Ink);
                Stroke(x+w*.19f*k,y+h*.1f,x+w*.24f*k,y+h*.48f,w*.07f,Ink);
            }
        }else{
            for(int k=-1;k<=1;k+=2){
                Tri(new Vector2(x+k*w,y+h),new Vector2(x,y),new Vector2(x+k*w,y-h),Ink);
                Stroke(x-w,y+k*h,x+w,y-k*h,h*.29f,Gold);
            }
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();
        if(look==null || look.Length!=10)return;
        v=mesh;
        var skin=Skin(look);
        Color dark=Color.Lerp(skin,Ink,.26f), hair=Hair[look[2]];
        int cut=look[1],hat=look[6],shirt=look[7],pants=look[8],shoes=look[9];
        if(cut==3 || cut==4)Dot(0,72,75,84,hair);
        if(cut==5)for(int i=-1;i<=1;i+=2)Dot(i*53,138,30,30,hair);
        if(!portrait){
            for(int k=-1;k<=1;k+=2){
                Stroke(k*22,-48,k*29,-145,44,Ink);
                Stroke(k*22,-48,k*29,-145,37,Cloth(pants,C(0x39536F)));
                if(pants!=0)Stroke(k*34,-60,k*40,-134,6,Gold);
                Badge(pants,23*k,-87,14,10);
                Dot(k*36,-149,33,17,Ink);
                Dot(k*36,-145,29,15,Cloth(shoes,Ivory));
                Stroke(k*9,-156,k*65,-156,7,Ivory);
                Badge(shoes,k*39,-145,16,8);
                float wristY=-55+cheer*146;
                float ex=k*(68+cheer*24);
                Stroke(k*40,2,ex,wristY*.48f,36,Ink);
                Stroke(k*40,2,ex,wristY*.48f,29,Cloth(shirt,C(0x1CB4A1)));
                Stroke(ex,wristY*.48f,k*81,wristY,22,skin);
                Dot(k*81,wristY,15,16,skin);
                Dot(k*70,wristY+6,6,8,skin);
            }
            Dot(0,2,51,23,Cloth(shirt,C(0x1CB4A1)));
            Stroke(-48,-29,48,-29,74,Ink);
            Stroke(-44,-28,44,-28,69,Cloth(shirt,C(0x1CB4A1)));
            Stroke(-42,-56,42,-56,6,shirt==0?Ivory:Gold);
            Dot(0,14,18,14,dark);
            if(shirt==0){
                Stroke(0,-12,0,-44,18,Ivory);
                for(int i=-1;i<=1;i++)Dot(i*4,-28+i*10,2,2,Ink);
            }else Badge(shirt,0,-26,38,22);
        }
        for(int k=-1;k<=1;k+=2)Dot(58*k,78,14,18,dark);
        Dot(0,85,63,68,Ink);Dot(0,85,60,65,skin);
        Dot(0,72,54,50,skin);
        if(cut!=0){
            Dot(0,123,61,33,hair);
            for(int i=-3;i<=3;i++){
                float x=i*16;
                if(cut==2 || cut==5)Dot(x,125+14*Mathf.Cos(i*.6f),23,23,hair);
                if(cut==3)Dot(x,122+x*.19f,16,20,hair);
                if(cut==4 && Mathf.Abs(i)==3)
                    for(int j=0;j<6;j++)Dot(x*1.24f,115-14*j,10,15,hair);
            }
        }
        for(int k=-1;k<=1;k+=2){
            float x=k*24;
            Stroke(x-12,104-k*2,x+12,104+k*2,6,hair);
            Dot(x,85,14,16,Ivory);Dot(x,84,10,12,Eyes[look[3]]);
            Dot(x,84,6,9,Ink);Dot(x+3,90,3,3,Color.white);
            if(look[5]!=0){
                for(int i=0;i<24;i++){
                    float a=i*Mathf.PI/12,b=a+Mathf.PI/12;
                    Stroke(x+20*Mathf.Cos(a),84+19*Mathf.Sin(a),x+20*Mathf.Cos(b),84+19*Mathf.Sin(b),4,Ink);
                }
                if(look[5]==2){Dot(x,84,20,18,Ink);Stroke(x-10,83,x+1,95,4,C(0x698FA6));}
                Stroke(-6,85,6,85,4,Ink);
            }
        }
        Dot(0,67,7,4,dark);
        if(look[4]==2)Dot(0,45,42,27,hair);
        Dot(0,46,19,11,Ink);Stroke(-14,50,14,50,6,Ivory);
        if(look[4]>0)for(int k=-1;k<=1;k+=2)Dot(k*11,58,14,5,hair);
        if(hat!=0){
            Dot(0,137,67,34,Cloth(hat,Blue));
            Badge(hat,0,138,35,17);
            Stroke(-68,118,75,118,10,Ink);
            Stroke(-65,121,72,121,6,Gold);
        }
        v=null;
    }
}
