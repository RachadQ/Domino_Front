using UnityEngine;
using UnityEngine.UI;

// A shared jagged edge between adjacent wedges keeps the table solid until impact.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DominoBreak : MaskableGraphic
{
    static readonly Color Ink=new Color32(11,22,30,255), Gold=new Color32(255,190,62,255),
        Wood=new Color32(165,74,32,255), Edge=new Color32(83,35,24,255),
        Felt=new Color32(18,109,98,255), Ivory=new Color32(255,245,202,255);
    static readonly Vector2[] outline={
        new(-480,228),new(-240,228),new(74,228),new(330,228),new(480,228),
        new(480,26),new(480,-228),new(192,-228),new(-52,-228),new(-320,-228),
        new(-480,-228),new(-480,-38)
    };
    public Vector2 contact;
    float t;
    VertexHelper mesh;
    public void Sample(float seconds){t=seconds;SetVerticesDirty();}
    static Vector2 Unit(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    static float Seed(int k)=>Mathf.Repeat(Mathf.Sin(k*24.176f+8)*8103,1);
    static Vector2 Rotate(Vector2 p,float a)=>new Vector2(p.x*Mathf.Cos(a)-p.y*Mathf.Sin(a),p.x*Mathf.Sin(a)+p.y*Mathf.Cos(a));

    void Tri(Vector2 a,Vector2 b,Vector2 c,Color color)
    {
        int n=mesh.currentVertCount;
        mesh.AddVert(a,color,Vector2.zero);mesh.AddVert(b,color,Vector2.zero);mesh.AddVert(c,color,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);
    }

    void Line(Vector2 a,Vector2 b,float width,Color color)
    {
        var n=Vector2.Perpendicular((b-a).normalized)*width*.5f;
        Tri(a-n,a+n,b+n,color);Tri(a-n,b+n,b-n,color);
    }

    void Disc(Vector2 c,float r,Color color)
    {
        for(int i=0;i<12;i++)Tri(c,c+Unit(i*Mathf.PI/6)*r,c+Unit((i+1)*Mathf.PI/6)*r,color);
    }

    Vector2 Crack(int i,int step)
    {
        var corner=outline[i];
        float jitter=step==0 || step==8?0:(Seed(i*17+step)-.5f)*38;
        return Vector2.Lerp(contact,corner,step/8f)+Vector2.Perpendicular(corner.normalized)*jitter;
    }

    void Slab(int i)
    {
        int j=(i+1)%outline.Length;
        var center=(outline[i]+outline[j])*.33f;
        float q=Mathf.Max(0,t-.055f-.06f*Seed(i));
        float spin=q*(Seed(i+10)-.5f)*4;
        var drift=center.normalized*(q*(175+Seed(i)*310))+Vector2.up*(q*170-670*q*q);
        Vector2 P(Vector2 p)=>center+drift+Rotate(p-center,spin);
        for(int k=0;k<8;k++){
            var a=P(Crack(i,k));var b=P(Crack(j,k));
            var c=P(Crack(j,k+1));var d=P(Crack(i,k+1));
            var color=k==7?Wood:Felt;
            Tri(a,b,c,color);Tri(a,c,d,color);
            if(t>0 && t*130>k){
                Line(a,d,6,Ink);
                Line(b,c,2,Gold);
            }
        }
        var x=P(outline[i]);var y=P(outline[j]);
        Line(x,y,18,Edge);
        Line(x,y,7,Gold);
        Line(P(Crack(i,7)),P(Crack(j,7)),6,Edge);
        for(int n=1;n<=3;n++){
            float f=n*.25f;
            var point=Vector2.Lerp(Vector2.Lerp(P(Crack(i,7)),P(Crack(j,7)),f),Vector2.Lerp(x,y,f),.5f);
            Disc(point,5,Edge);Disc(point,3,Gold);
        }
        for(int k=0;k<4;k++){
            var from=Vector2.Lerp(outline[i],outline[j],Seed(i*10+k)*.45f);
            var to=Vector2.Lerp(outline[i],outline[j],.54f+Seed(i+k)*.4f);
            Line(P(from*(.915f+k*.016f)),P(to*(.915f+k*.016f)),1.5f,Edge);
        }
    }

    protected override void OnPopulateMesh(VertexHelper v)
    {
        mesh=v;v.Clear();
        for(int i=0;i<outline.Length;i++)Slab(i);

        for(int i=0;i<84;i++){
            float a=i*2.39996f;
            var d=Unit(a);
            if(t<0){
                float tension=Mathf.Clamp01((t+1.6f)*.8f);
                float radius=360+Mathf.Repeat(-t*480+i*71,470);
                Tri(d*radius,d*1100+Vector2.Perpendicular(d)*18,d*1160,new Color(1,.8f,.42f,.26f*tension));
                continue;
            }
            float q=t-Seed(i)*.09f;
            if(q<0 || q>1.8f)continue;
            var p=contact+d*q*(240+Seed(i+3)*950)+Vector2.up*q*(310-580*q);
            var length=Unit(a+q*12)*(7+Seed(i+5)*42);
            Tri(p-length,p+length,p+Vector2.Perpendicular(length)*.38f,i%3==0?Gold:i%3==1?Wood:Ivory);
            if(t<.32f)Tri(d*(80+t*750),d*(130+Seed(i)*600+t*800),d*(90+t*770)+Vector2.Perpendicular(d)*14,new Color(1,.93f,.61f,1-t/.32f));
        }
        mesh=null;
    }
}
