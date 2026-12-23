using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed partial class LocalDominoTable
{
    bool profileOpen,gameSettings;
    bool Highlights => Session?.HighlightMoves ?? PlayerPrefs.GetInt("Offline.highlightMoves",1)!=0;
    bool Animations => Session?.ShowFinishers ?? PlayerPrefs.GetInt("Offline.finishers",1)!=0;

    void GameplayRows(float y)
    {
        PreferenceRow("Highlight playable tiles",y,Highlights,()=>{
            if(Session!=null)Session.ToggleHighlights();
            else {PlayerPrefs.SetInt("Offline.highlightMoves",Highlights?0:1);PlayerPrefs.Save();}
        });
        PreferenceRow("Tile animations",y-86,Animations,()=>{
            if(Session!=null)Session.ToggleFinishers();
            else {PlayerPrefs.SetInt("Offline.finishers",Animations?0:1);PlayerPrefs.Save();}
        });
    }

    void CloseGameSettings()
    {
        gameSettings=false;
        Draw();
    }

    void GameSettingsScreen()
    {
        Box("Settings border",0,0,838,486,Brass);
        Box("Settings panel",0,0,830,478,Dark);
        Label("Gameplay settings",0,174,760,38,Gold,true);
        GameplayRows(78);
        Label(multiplayer?"Live play continues while settings are open.":"Saved on this device",0,-88,780,22,Mint);
        ActionButton("Done",0,-168,CloseGameSettings);
    }
    Texture2D portraits;

    void Portrait(int index,float x,float y,float size,bool picker=false)
    {
        if(!picker && character?.Length==10 && Session.SignedIn){
            Character(character,x,y,size,true);
            return;
        }
        if(!portraits) portraits=Resources.Load<Texture2D>("PlayerPortraits");
        var image=Node("Avatar "+index,x,y,size,size).gameObject.AddComponent<RawImage>();
        image.texture=portraits;
        image.uvRect=new Rect((index%2)*.5f+.012f,index<2?.512f:.012f,.476f,.476f);
        image.raycastTarget=false;
    }

    void ProfileName(float x,float y,float width,float size)
    {
        var name=Label(Session.DisplayName??"Guest",x,y,width,size,Paper,true);
        name.richText=false;
        name.alignment=TextAlignmentOptions.MidlineLeft;
        name.enableAutoSizing=true;
        name.fontSizeMin=16;
        name.overflowMode=TextOverflowModes.Ellipsis;
    }

    void ProfileHeader()
    {
        Click(Box("Open profile",-368,335,400,80,Dark),OpenProfile);
        Box("Avatar frame",-524,335,74,74,Gold);
        Portrait(Session.Avatar,-524,335,66);
        ProfileName(-326,350,284,29);
        var link=Label("View profile  >",-326,318,284,19,Mint,true);
        link.alignment=TextAlignmentOptions.MidlineLeft;
    }

    void OpenProfile()
    {
        if(loading || submitting || dailyPopup)return;
        profileOpen=true;
        Draw();
    }

    void CloseProfile()
    {
        if(statsOpen){statsOpen=false;statsRequest++;Draw();return;}
        if(wardrobeOpen){ExitWardrobe();return;}
        if(savingLook)return;
        profileOpen=false;
        Draw();
    }

    void PreferenceRow(string title,float y,bool enabled,System.Action toggle)
    {
        Box(title,0,y,760,80,Velvet);
        Label(title,-90,y,520,27,Paper,true).alignment=TextAlignmentOptions.MidlineLeft;
        HomeButton(enabled?"On":"Off",276,y,160,enabled?Mint:Dark,enabled?Dark:Paper,()=>{
            toggle();
            Draw();
        });
    }

    void ProfileScreen()
    {
        if(statsOpen){StatsScreen();return;}
        if(wardrobeOpen){Wardrobe();return;}
        Box("Profile rim",0,0,846,766,Brass);
        Box("Profile panel",0,0,838,758,Dark);
        Label("Profile & settings",-178,316,425,38,Gold,true);
        HomeButton("Stats",100,316,158,Gold,Dark,OpenStats);
        HomeButton("Done",290,316,172,Mint,Dark,CloseProfile);
        Portrait(Session.Avatar,-313,194,112);
        ProfileName(68,217,580,36);
        Label(Session.SignedIn?"Signed in":"Guest account",68,169,580,23,Mint).alignment=TextAlignmentOptions.MidlineLeft;
        if(Session.SignedIn)HomeButton("Character & clothes",165,118,363,Gold,Dark,OpenWardrobe);
        else Label("Choose a profile picture",0,93,740,24,Paper,true);
        for(int i=0;i<4;i++){
            int choice=i;
            float x=(i-1.5f)*167;
            Click(Box("Choose avatar "+i,x,8,124,124,i==Session.Avatar?Gold:Velvet),()=>{
                if(savingLook || loading)return;
                Session.ChooseAvatar(choice);
                if(Session.SignedIn && character?.Length==10){SaveCharacter(System.Array.Empty<int>(),0);return;}
                Draw();
            });
            Portrait(i,x,8,108,true);
        }
        GameplayRows(-95);
        if(Session.SignedIn) PreferenceRow("Daily reward popup",-267,Session.DailyReminders,Session.ToggleReminders);
        Label("Preferences saved locally",-144,-340,420,22,Mint);
        HomeButton(Session.SignedIn?"Sign out":"Sign in",243,-340,238,Gold,Dark,()=>{
            if(loading || submitting)return;
            if(savingLook)return;
            profileOpen=false;
            SwitchPlayer();
        });
    }
}
