using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class DominoCrowd : MaskableGraphic
{
    static readonly Color Ink=new Color32(17,22,40,255),Cream=new Color32(255,244,201,255),
        Gold=new Color32(255,192,49,255),Teal=new Color32(17,144,129,255);
    static readonly Color[] Shirts={new Color32(246,91,64,255),Teal,Gold,new Color32(138,102,220,255),new Color32(255,132,35,255)};
    static readonly Color[] Skin={new Color32(153,77,50,255),new Color32(202,113,65,255),new Color32(132,64,45,255)};
    VertexHelper mesh;
    public bool customWinner;
    float t;
    public void Sample(float time){
        t=time;SetVerticesDirty();
    }
    static Vector2 Dir(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    void Triangle(Vector2 a,Vector2 b,Vector2 c,Color col){
        int n=mesh.currentVertCount;
        mesh.AddVert(a,col,Vector2.zero);mesh.AddVert(b,col,Vector2.zero);mesh.AddVert(c,col,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);
    }
    void Bar(Vector2 a,Vector2 b,float width,Color col){
        var n=Vector2.Perpendicular((b-a).normalized)*width*.5f;
        Triangle(a-n,a+n,b+n,col);Triangle(a-n,b+n,b-n,col);
    }
    void Oval(Vector2 p,float w,float h,Color col){
        Vector2 At(int i)=>p+Vector2.Scale(Dir(i*Mathf.PI/10),new Vector2(w,h));
        for(int i=0;i<20;i++)Triangle(p,At(i),At(i+1),col);
    }
    void Person(int i)
    {
        bool winner=i==2;
        float elapsed=t-.065f*Mathf.Abs(i-2);
        float beat=elapsed/.425f+i*.08f;
        float excitement=Mathf.SmoothStep(0,1,elapsed*4);
        float u=Mathf.Repeat(beat,1);
        float jump=excitement*4*u*(1-u);

        float x=(i-2)*203+Mathf.Sin(beat*Mathf.PI)*15*excitement;
        float y=23+jump*(winner?25:73);
        Vector2 P(float dx,float dy)=>new Vector2(x+dx,y+dy);
        var skin=Skin[i%3];
        var shirt=Shirts[i];
        for(int k=-1;k<=1;k+=2){

            float arm=excitement;
            var shoulder=P(k*45,22);
            var elbow=P(k*85,Mathf.Lerp(-28,83,arm));
            var wrist=P(k*(73+20*Mathf.Sin(beat*3)),Mathf.Lerp(-55,149+jump*21,arm));
            Bar(shoulder,elbow,35,Ink);Bar(elbow,wrist,27,Ink);
            Bar(shoulder,elbow,28,shirt);Bar(elbow,wrist,19,skin);
            Oval(elbow,11,11,skin);
            Oval(wrist,17,18,skin);
            if(arm>.5f)for(int f=-1;f<=1;f++)
                Bar(wrist+new Vector2(f*8,4),wrist+new Vector2(f*12,25-f*f*6),7,skin);
        }
        Bar(P(0,-160),P(0,19),132,Ink);
        Bar(P(0,-160),P(0,19),122,shirt);
        Oval(P(0,14),61,26,shirt);
        Bar(P(-56,-3),P(56,-3),8,Cream);
        Bar(P(0,30),P(0,70),35,skin);
        var head=P(0,87);
        if(i%2==1)for(int k=0;k<12;k++)Oval(head+Dir(k*Mathf.PI/6)*40+Vector2.up*13,21,21,Ink);
        Oval(head,49,54,Ink);Oval(head,44,49,skin);
        Oval(head+Vector2.up*36,46,18,Ink);
        if(winner || i==4){
            Oval(head+Vector2.up*43,48,22,shirt);
            Bar(head+new Vector2(-61,33),head+new Vector2(42,33),11,Cream);
        }
        for(int k=-1;k<=1;k+=2){
            var eye=head+new Vector2(k*18,7);
            Oval(eye,10,11,Cream);Oval(eye+Vector2.down*3,5,7,Ink);
            Bar(eye+new Vector2(-10,17),eye+new Vector2(10,17+4*k),5,Ink);
        }
        var mouth=head+Vector2.down*19;
        Oval(mouth,18,5+excitement*(5+jump*5),Ink);
        Bar(mouth+new Vector2(-12,3),mouth+new Vector2(12,3),5,Cream);
    }

    protected override void OnPopulateMesh(VertexHelper v)
    {
        mesh=v;v.Clear();
        for(int i=0;i<5;i++)if(!customWinner || i!=2)Person(i);
        if(t>0)for(int i=0;i<90;i++){
            float a=i*2.39996f;
            var d=Dir(a+t*5);
            float age=Mathf.Repeat(t+i*.173f,2.8f);
            if(t<2.5f && age>t)continue;
            var p=new Vector2(497*Mathf.Sin(a)+age*26*Mathf.Cos(a*3),440-310*age);
            Bar(p-d*9,p+d*9,6,Shirts[i%5]);
        }
        mesh=null;
    }
}
