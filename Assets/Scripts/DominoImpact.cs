using UnityEngine;
using UnityEngine.UI;

// One procedural Canvas mesh. No particle textures, extra cameras or scene lights.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DominoImpact : MaskableGraphic
{
    int style;
    float time;
    public static Color Accent(int id) => id==1 ? new Color32(62,240,255,255)
        : id==2 ? new Color32(255,91,46,255) : new Color32(255,207,82,255);

    public void Sample(int id,float seconds)
    {
        style=id;
        time=seconds;
        SetVerticesDirty();
    }

    static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    static Color Fade(Color c,float alpha) { c.a=Mathf.Clamp01(alpha); return c; }
    static float Noise(int i)
    {
        float x=Mathf.Sin(37.731f*i+4.71f)*2188;
        return x-Mathf.Floor(x);
    }

    static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color start,Color end)
    {
        int i=v.currentVertCount;
        v.AddVert(a,start,Vector2.zero);
        v.AddVert(b,start,Vector2.zero);
        v.AddVert(c,end,Vector2.zero);
        v.AddVert(d,end,Vector2.zero);
        v.AddTriangle(i,i+1,i+2);
        v.AddTriangle(i,i+2,i+3);
    }

    static void Ray(VertexHelper v,Vector2 a,Vector2 b,float width,Color start,Color end,float taper=1)
    {
        var normal=Vector2.Perpendicular(b-a).normalized*width*.5f;
        Quad(v,a-normal,a+normal,b+normal*taper,b-normal*taper,start,end);
    }

    static void Ring(VertexHelper v,float radius,float width,Color c,bool segmented=false)
    {
        for(int i=0;i<96;i++)
        {
            if(segmented && i%12<3) continue;
            Vector2 a=Dir(i*Mathf.PI/48), b=Dir((i+1)*Mathf.PI/48);
            Quad(v,a*radius,b*radius,b*(radius+width),a*(radius+width),c,Fade(c,0));
        }
    }

    protected override void OnPopulateMesh(VertexHelper v)
    {
        v.Clear();
        float t=time;
        Color tint=Accent(style);
        Color secondary=style==1 ? new Color32(158,90,255,255) :
            style==2 ? new Color32(255,185,40,255) : new Color32(255,249,198,255);
        if(t<0)
        {
            float charge=Mathf.Clamp01(1+t/.46f);
            Ring(v,180-120*charge,14,Fade(tint,charge),true);
            for(int i=0;i<24;i++)
            {
                Vector2 d=Dir(i*2.4f+charge*.55f);
                float r=(1-charge)*(110+Noise(i)*240)+18;
                Ray(v,d*r,d*(r+72),4,Fade(tint,charge),Fade(tint,0));
            }
            return;
        }
        float flash=Mathf.Exp(-7*t), radius=1-Mathf.Exp(-4*t);
        Ring(v,0,340,Fade(secondary,flash*.9f));
        Ring(v,radius*330,16,Fade(tint,1-t*1.6f),style==1);
        Ring(v,radius*255,7,Fade(Color.white,1-t*2));
        for(int i=0;i<36;i++)
        {
            Vector2 d=Dir(i*2.4f);
            Ray(v,d*30,d*(110+Noise(i)*400),22,Fade(tint,.9f*flash),Fade(tint,0),.08f);
        }
        if(style==1 && t<.68f)
        {
            for(int i=0;i<9;i++)
            {
                Vector2 d=Dir(i*.69813f+.1f);
                Vector2 prev=d*25;
                for(int j=1;j<=11;j++)
                {
                    int k=i*120+j+Mathf.FloorToInt(t*16)*321;
                    Vector2 p=d*(30+j*(24+Noise(i)*18))*Mathf.Min(1,t*12)
                        +Vector2.Perpendicular(d)*(Noise(k)-.5f)*62;
                    float opacity=(1-t/.68f)*(1-j*.05f);
                    Ray(v,prev,p,18,Fade(secondary,.45f*opacity),Fade(tint,.45f*opacity));
                    Ray(v,prev,p,5,Fade(Color.white,opacity),Fade(tint,opacity));
                    prev=p;
                }
            }
        }
        for(int i=0;i<92;i++)
        {
            float age=t-.14f*Noise(i+1);
            if(age<0) continue;
            float life=.55f+Noise(i+4)*.98f;
            if(age>=life) continue;
            float a=i*2.39996f;
            Vector2 d=Dir(a);
            float speed=170+Noise(i)*440;
            float fall=style==1 ? 40 : 330;
            Vector2 velocity=d*speed+Vector2.up*(style==2 ? 290 : 100);
            Vector2 p=velocity*age*(1-.23f*age)+Vector2.down*(age*age*fall);
            float alpha=Mathf.Clamp01((life-age)*3);
            Color c=Fade(i%3==0 ? secondary : tint,alpha);
            float size=(6+Noise(i+2)*13)*alpha;
            if(style==0)
            {
                for(int j=0;j<4;j++)
                    Ray(v,p,p+Dir(j*Mathf.PI*.5f+age*2)*size,size*.42f,c,Fade(secondary,alpha*.55f),0);
            }
            else if(style==1)
            {
                Vector2 axis=Dir(a+age*6);
                Ray(v,p-axis*size,p+axis*size,size*.52f,c,Fade(Color.white,alpha),.3f);
            }
            else
            {
                Vector2 drift=velocity*(1-.46f*age)+Vector2.down*(2*age*fall);
                Ray(v,p,p-drift*.15f,size,c,Fade(tint,0),.1f);
                Ray(v,p,p-drift*.06f,size*.48f,Fade(Color.white,alpha),Fade(secondary,0),.05f);
            }
        }
    }
}
