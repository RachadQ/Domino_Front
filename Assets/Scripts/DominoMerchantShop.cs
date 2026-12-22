using UnityEngine;
using UnityEngine.UI;

public sealed partial class LocalDominoTable
{
    RectTransform counter;
    Texture2D merchantPortrait;
    static readonly Color Oak = new Color32(85,43,26,255);
    static readonly Color Brass = new Color32(198,136,62,255);
    static readonly Color Velvet = new Color32(15,52,53,255);
    static readonly Color Plum = new Color32(159,28,70,255);

    void Merchant()
    {
        // Keep the tall portrait beside the counter on wide screens and above it on phones.
        bool narrow = h>w*1.18f;
        float scale = narrow ? Mathf.Min(w/940,h/1250) : Mathf.Min(w/1460,h/805);
        counter=Node("Market",0,0,0,0);
        counter.localScale=Vector3.one*scale;
        float x=narrow ? 0 : -462;
        float y=narrow ? 380 : 0;
        float width=narrow ? 894 : 480;
        float height=narrow ? 426 : 720;
        Box("Portrait frame",x,y,width+16,height+16,Oak);
        Box("Brass trim",x,y,width+7,height+7,Gold);
        if (!merchantPortrait) merchantPortrait=Resources.Load<Texture2D>("DominoMerchant");
        var portrait=Node("Nia",x,y,width,height).gameObject.AddComponent<RawImage>();
        portrait.texture=merchantPortrait;
        portrait.raycastTarget=false;
        if (narrow) portrait.uvRect=new Rect(0,.49f,1,.318f);
        float sign=y-height/2+57;
        Box("Shop sign",x,sign,418,96,Brass);
        Box("Inlay",x,sign,410,88,Oak);
        Label("Nia's Domino Shop",x,sign+15,400,34,Paper,true);
        Label("T I L E S    &    F I N I S H E R S",x,sign-21,395,18,Gold,true);

        counter=Node("Merchant counter",narrow ? 0 : 246,narrow ? -227 : 0,0,0);
        Box("Carved counter",0,-5,926,741,Oak);
        Box("Rim",0,0,916,732,Brass);
        Box("Display",0,0,906,722,Dark);
        Box("Shelf edge",0,238,840,3,Brass);

        if (previewTheme>=0) Label(DominoArt.Titles[previewTheme],-232,298,390,42,Paper,true);
        else
        {
            Tab("Tile sets",-322,!showroom);
            Tab("FX packs",-118,showroom);
        }
        Balance(false,103,coins);
        Balance(true,311,rubies);
        if (confirm>=0) PurchaseReview();
        else if (showroom) ShowFx();
        else ThemeMenu();
    }

    void Balance(bool premium,float x,int value)
    {
        Box("Balance",x,298,195,58,Velvet);
        if (premium)
        {
            var gem=Box("Ruby",x-64,298,23,23,new Color32(236,38,92,255));
            gem.sprite=null;
            gem.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            var glint=Box("Facet",x-64,303,11,11,new Color32(255,162,174,255));
            glint.sprite=null;
            glint.rectTransform.localRotation=gem.rectTransform.localRotation;
        }
        else
        {
            Box("Coin",x-64,298,33,33,Brass);
            Box("Mint",x-64,300,26,26,Gold);
            Label("C",x-64,300,24,17,Oak,true);
        }
        Label(Session==null ? "Offline" : loading ? "..." : walletReady ?
            value+(premium ? " Rubies" : " Coins") : "Unavailable",x+17,298,147,22,Paper,true);
    }

    void Tab(string title,float x,bool active)
    {
        var button=Box(title,x,298,191,58,active ? Gold : Velvet);
        Label(title,x,298,188,26,active ? Dark : Paper,true);
        if (active) return;
        Click(button,()=>{
            if (loading) return;
            if (editing>=0 && Session==null)
            {
                PlayerPrefs.SetString(ThemeKey,string.Concat(themes));
                PlayerPrefs.Save();
            }
            showroom=!showroom;
            editing=showroom ? -1 : 0;
            previewTheme=confirm=-1;
            notice=null;
            Draw();
        });
    }

    void PurchaseReview()
    {
        int id=confirm;
        bool theme=editing>=0;
        bool premium=(theme ? (string)sets[id]["currency"] : Currency(id))=="Rubies";
        string currency=premium ? "Rubies" : "Coins";
        string item=theme ? DominoArt.Titles[id] : FxNames[id];
        int price=theme ? themePrices[id] : prices[id];
        int balance=premium ? rubies : coins;
        int remaining=balance-price;
        Label("Review purchase",0,179,800,38,Paper,true);
        Box("Item tray",-221,-26,356,306,Velvet);
        if (theme)
        {
            for (int i=0;i<3;i++)
            {
                var sample=Box("Tile",-221+(i-1)*84,8,76,152,Color.white,art.Face(i+1,6-i,id));
                sample.rectTransform.localRotation=Quaternion.Euler(0,0,(1-i)*9);
            }
        }
        else
        {
            var burst=Node("Effect",-221,14,1000,1000).gameObject.AddComponent<DominoImpact>();
            burst.raycastTarget=false;
            burst.rectTransform.localScale=Vector3.one*.33f;
            burst.Sample(id,.26f);
            Box("Tile",-221,14,62,124,Color.white,art.Face(4,4,themes[0]));
        }
        Label(item,-221,-103,350,30,Paper,true);
        Label(theme ? "Tile set" : "Placement + finisher",-221,-141,340,21,Mint);
        Box("Receipt",183,-26,413,306,Paper);
        Label("Your balance",183,86,390,23,Oak,true);
        Label(balance+" "+currency,183,47,388,31,Dark,true);
        Label("Price     "+price+" "+currency,183,-10,390,26,Oak);
        Box("Total line",183,-50,340,2,Brass);
        Label(remaining<0 ? "Need "+(-remaining)+" more "+currency : remaining+" "+currency+" left",
            183,-102,396,28,remaining<0 ? Plum : Dark,true);
        string message=remaining>=0 ? "Buy once and keep it in your collection." :
            premium ? "Rubies are sold on Google Play and the Apple App Store." :
            "Earn "+reward+" Coins each round and "+bonus+" extra for a win.";
        Label(notice ?? message,0,-217,848,22,Mint);
        ActionButton("Cancel",-150,-289,()=>{confirm=-1;notice=null;Draw();});
        if (remaining>=0)
            ActionButton("Confirm buy",150,-289,()=>{
                if (loading || !walletReady || Session==null) return;
                Wallet(theme ? "buyTheme" : "buy",id);
            });
        else if (premium && store?.Price!=null)
            ActionButton(store.Price,150,-289,BuyRubies);
        else
            ActionButton(home?"Home":"To table",150,-289,()=>{
                confirm=previewTheme=-1;
                showroom=false;
                notice=null;
                Resume();
            });
    }
}
