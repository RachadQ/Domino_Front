using UnityEngine;

// Tile faces are drawn once per table, at twice their typical display size.
public sealed class DominoArt : System.IDisposable
{
    public static readonly string[] Titles = {"Ivory","Lagoon","Ember","Orchid","Midnight","Jade","Crimson"};
    readonly Sprite[,,] faces = new Sprite[Titles.Length,7,7];
    public readonly Sprite Panel;
    public readonly Sprite Felt;
    public readonly Sprite Glow;
    static readonly Color Ink = new Color32(23,38,46,255);
    static readonly Color Ivory = new Color32(255,249,226,255);

    public DominoArt()
    {
        Glow = Draw(128,128,(x,y)=>{
            float r=new Vector2(x-64,y-64).magnitude/64;
            float a=Mathf.Clamp01((1-r)*1.95f);
            return new Color(1,1,1,a*a);
        });
        Panel = Draw(48,48,(x,y) => Rounded(Color.white,x,y,48,48,19),20);
        Felt = Draw(512,512,(x,y) => {
            float d = new Vector2(x-256,y-256).magnitude/350f;
            return Color.Lerp(new Color32(23,101,91,255),new Color32(6,43,47,255),d);
        });
    }

    static Color Rounded(Color c,float x,float y,int w,int h,float r)
    {
        float dx = Mathf.Max(0,Mathf.Abs(x-w*.5f)-w*.5f+r);
        float dy = Mathf.Max(0,Mathf.Abs(y-h*.5f)-h*.5f+r);
        c.a = Mathf.Clamp01(r-Mathf.Sqrt(dx*dx+dy*dy));
        return c;
    }

    static Sprite Draw(int w,int h,System.Func<float,float,Color> pixel,int border=0)
    {
        var texture = new Texture2D(w,h,TextureFormat.RGBA32,true) { wrapMode=TextureWrapMode.Clamp };
        var colors = new Color32[w*h];
        for (int y=0;y<h;y++)
            for (int x=0;x<w;x++) colors[y*w+x] = pixel(x+.5f,y+.5f);
        texture.SetPixels32(colors);
        texture.Apply(true,true);
        return Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,100,0,
            SpriteMeshType.FullRect,Vector4.one*border);
    }

    // Each pip is on a 3 by 3 grid, indexed from the lower left.
    static readonly int[] Masks = {0,16,68,84,325,341,365};

    static readonly Color[] Base = {
        Ivory, new Color32(60,226,210,255), new Color32(255,116,75,255),
        new Color32(205,154,255,255), new Color32(35,49,86,255),
        new Color32(11,97,72,255), new Color32(165,18,57,255)
    };
    static readonly Color[] Trim = {
        new Color32(177,130,62,255), new Color32(11,101,116,255),
        new Color32(162,57,32,255), new Color32(115,55,166,255),
        new Color32(255,206,101,255), new Color32(164,251,194,255), new Color32(255,193,134,255)
    };

    // One design per set. Hidden tiles never need values or a hand index.
    readonly Sprite[] backs = new Sprite[Titles.Length];
    public Sprite Back(int theme)
    {
        if (backs[theme]) return backs[theme];
        Color trim=Trim[theme], body=Base[theme];
        var back=Draw(128,256,(x,y)=>{
            float u=Mathf.Abs(x-64), v=Mathf.Abs(y-128);
            float edge=Mathf.Min(64-u,128-v);
            float radius=Mathf.Sqrt(u*u+v*v);
            float angle=Mathf.Atan2(v,u);
            Color c=Color.Lerp(body,Ink,.10f+.22f*(1-y/256));
            float line;
            switch(theme)
            {
                case 0: line=u+v; break;                              // Ivory lattice
                case 1: line=v+9*Mathf.Cos(u*.087f); break;           // Lagoon waves
                case 2: line=v-u*.8f; break;                          // Ember chevrons
                case 3: line=radius+7*Mathf.Cos(6*angle); break;      // Orchid petals
                case 4: line=radius; break;                           // Midnight rings
                case 5: line=Mathf.Max(u,v*.54f); break;               // Jade frames
                default: line=u-v*.55f; break;                        // Crimson facets
            }
            if(Mathf.Repeat(line,22)<4)c=Color.Lerp(c,trim,.54f);
            float diamond=u+v*.61f;
            if(diamond<48)c=diamond>43?trim:Color.Lerp(body,Ink,.52f);
            float crest=20+8*Mathf.Cos((4+2*(theme%4))*angle);
            if(radius<crest)c=trim;
            if(u+v*.66f<9)c=body;
            if(u+Mathf.Abs(v-95)<10)c=trim;
            if(edge<13)c=edge<4?Color.Lerp(body,Ink,.58f):edge<9?trim:body;
            return Rounded(c,x,y,128,256,14);
        });
        back.name=Titles[theme]+" back";
        return backs[theme]=back;
    }

    public Sprite Face(int top,int bottom,int theme)
    {
        if (faces[theme,top,bottom]) return faces[theme,top,bottom];
        Color trim = Trim[theme], pip = theme>=5 ? Ivory : theme==4 ? trim : Ink;
        var face = Draw(128,256,(x,y) => {
            float dx=x-64, dy=y-128;
            float edge = Mathf.Min(64-Mathf.Abs(dx),128-Mathf.Abs(dy));
            Color c = Color.Lerp(Base[theme]*.83f, Base[theme], .25f+.75f*y/256);
            // Fine engraving behind the pips and a distinct center stud per finish.
            float mark = dx*dx+dy*dy;
            switch (theme)
            {
                case 1:
                    if ((y+4*Mathf.Sin(x*.10f))%19<2) c=Color.Lerp(c,Color.white,.22f);
                    break;
                case 2:
                    if ((y+Mathf.Abs(dx)*.6f)%26<4) c=Color.Lerp(c,trim,.18f);
                    mark = Mathf.Abs(dx)*6+Mathf.Abs(dy)*6;
                    break;
                case 3:
                    if ((y+x)%32<2 || (y-x+128)%32<2) c=Color.Lerp(c,Color.white,.22f);
                    mark = Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy))*8;
                    break;
                case 5:
                    float vein=y+.65f*x+7*Mathf.Sin(y*.083f+x*.044f);
                    c=Color.Lerp(c,trim,.19f*Mathf.Pow(Mathf.Abs(Mathf.Sin(vein*.064f)),7));
                    if (edge<3) c=trim;
                    break;
                case 6:
                    if ((x+y)%38<2 || (256+y-x)%38<2) c=Color.Lerp(c,trim,.16f);
                    if (edge<4 || (edge>7 && edge<9)) c=trim;
                    mark=(Mathf.Abs(dx)+Mathf.Abs(dy))*5;
                    break;
                case 4:
                    if (edge<3 || (edge>6 && edge<8)) c=trim;
                    break;
            }
            if (y<6) c=Color.Lerp(c,trim,.75f);
            if (Mathf.Abs(dy)<1.7f && Mathf.Abs(dx)<54 || mark<48) c=trim;
            int col=(int)(x/42.67f), row=(int)((y%128)/42.67f);
            if ((Masks[y>128 ? top : bottom] & (1<<(row*3+col)))!=0)
            {
                dx=x-(28+36*col);
                dy=y%128-(28+36*row);
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                if (r<13) c=r>11.5f ? Color.Lerp(pip,c,.55f) : pip;
            }
            return Rounded(c,x,y,128,256,14);
        });
        face.name = Titles[theme]+" "+top+"-"+bottom;
        return faces[theme,top,bottom] = face;
    }

    static void Release(Sprite s)
    {
        if (!s) return;
        Object.Destroy(s.texture);
        Object.Destroy(s);
    }

    public void Dispose()
    {
        foreach (var s in faces) Release(s);
        foreach (var s in backs) Release(s);
        Release(Panel);
        Release(Glow);
        Release(Felt);
    }
}
