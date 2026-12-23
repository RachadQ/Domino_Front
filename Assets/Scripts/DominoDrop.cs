using UnityEngine;
using UnityEngine.UI;

// Coordinates are relative to the table centre, like the moving tile.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DominoDrop : MaskableGraphic
{
    Vector2 plane, rider, target;
    public bool customJumper;
    float progress, age, lift;
    int style;
    static readonly Color Ink=new Color32(14,34,48,255);
    static readonly Color Cream=new Color32(255,245,206,255);

    public void Sample(int effect,Vector2 aircraft,Vector2 hands,Vector2 end,float u,float seconds,float rise)
    {
        style=effect; plane=aircraft; rider=hands; target=end;
        progress=u; age=seconds; lift=rise;
        SetVerticesDirty();
    }

    static void Triangle(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Color tint)
    {
        int n=v.currentVertCount;
        v.AddVert(a,tint,Vector2.zero);
        v.AddVert(b,tint,Vector2.zero);
        v.AddVert(c,tint,Vector2.zero);
        v.AddTriangle(n,n+1,n+2);
    }

    static void Line(VertexHelper v,Vector2 a,Vector2 b,float diameter,Color tint)
    {
        var n=Vector2.Perpendicular(b-a).normalized*(diameter*.5f);
        Triangle(v,a-n,a+n,b+n,tint);
        Triangle(v,a-n,b+n,b-n,tint);
    }

    static void Oval(VertexHelper v,Vector2 p,float x,float y,Color tint)
    {
        Vector2 Point(float a)=>p+new Vector2(x*Mathf.Cos(a),y*Mathf.Sin(a));
        for(int i=0;i<24;i++) Triangle(v,p,Point(i*Mathf.PI/12),Point((i+1)*Mathf.PI/12),tint);
    }

    void Aircraft(VertexHelper v,Color gold)
    {
        Vector2 P(float x,float y)=>plane+new Vector2(x,y);
        Line(v,P(-350,7),P(-80,7),5,new Color(1,1,1,.35f));
        Triangle(v,P(-95,0),P(-132,58),P(-56,8),gold);
        Triangle(v,P(-30,8),P(-80,58),P(34,10),Ink);
        Oval(v,P(0,0),121,27,Ink);
        Oval(v,P(1,2),117,23,Cream);
        Oval(v,P(64,16),32,17,Ink);
        Oval(v,P(65,17),27,12,new Color32(96,206,215,255));
        Line(v,P(-104,-7),P(109,-7),8,gold);
        for(int i=0;i<4;i++)Oval(v,P(-25+16*i,9),5,6,Ink);
        Line(v,P(-52,-18),P(-52,16),25,Ink);
        Triangle(v,P(-92,-59),P(45,-5),P(-18,-5),Ink);
        Triangle(v,P(-81,-52),P(26,-8),P(-14,-8),gold);
        Line(v,P(118,0),P(132,0),13,Ink);
        Oval(v,P(131,0),4,14+33*Mathf.Abs(Mathf.Sin(age*44)),Cream);
    }

    void Jumper(VertexHelper v,Color gold)
    {
        float size=lift*Mathf.Clamp01(1-age*4);
        if(size<=0 || progress<=0)return;
        float tuck=Mathf.SmoothStep(0,1,progress);
        Vector2 P(float x,float y)=>rider+new Vector2(x,y)*size;
        void Limb(Vector2 a,Vector2 b,float d,Color tint)=>Line(v,a,b,d*size,tint);
        var hip=P(-41+38*tuck,42+10*tuck);
        var chest=P(-10,49-18*tuck);
        for(int i=-1;i<=1;i+=2){
            var knee=P(-48+42*tuck+i*20,60);
            var boot=P(-85+79*tuck+i*25,83-53*tuck);
            Limb(hip,knee,14,Ink);
            Limb(knee,boot,11,gold);
            Limb(boot,boot+Vector2.up*13*size,15,Ink);
        }
        Limb(hip,chest,30,Ink);
        Limb(hip,chest,19,gold);
        Oval(v,P(0,67-19*tuck),22*size,22*size,Ink);
        Oval(v,P(0,68-19*tuck),19*size,19*size,gold);
        Oval(v,P(4,64-19*tuck),17*size,10*size,Ink);
        Limb(P(0,68-19*tuck),P(13,68-19*tuck),3,Cream);
        for(int i=-1;i<=1;i+=2){
            var elbow=P(32*i,31-9*tuck);
            var hand=P(17*i,0);
            Limb(chest,elbow,12,Ink);
            Limb(elbow,hand,11,gold);
            Oval(v,hand,8*size,8*size,Cream);
        }
    }

    protected override void OnPopulateMesh(VertexHelper v)
    {
        v.Clear();
        var tint=DominoImpact.Accent(style);
        if(style==0){
            Aircraft(v,tint);
            if(!customJumper)Jumper(v,tint);
        }else if(style==1 && age<.18f){
            for(int branch=-1;branch<=1;branch++){
                Vector2 prev=rider;
                for(int j=1;j<=12;j++){
                    var p=rider+new Vector2(branch*j*12+Mathf.Sin(j*41+Mathf.Floor(age*24))*28,j*76);
                    Line(v,prev,p,branch==0?16:5,tint);
                    Line(v,prev,p,branch==0?6:2,Cream);
                    prev=p;
                }
            }
        }else if(style==2 && age<0){
            var tail=(rider-target).normalized;
            if(tail.sqrMagnitude<.5f)tail=Vector2.up;
            for(int i=-4;i<=4;i++){
                var p=rider+Vector2.Perpendicular(tail)*i*10;
                Triangle(v,p-Vector2.right*11,p+Vector2.right*11,
                    p+tail*(285-39*Mathf.Abs(i)+36*Mathf.Sin(i+age*40)),i%2==0?tint:Cream);
            }
        }
    }
}
