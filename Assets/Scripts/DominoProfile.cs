using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed partial class LocalDominoTable
{
    bool profileOpen,gameSettings,deleteOpen,deletingAccount;
    string deleteError;
    TMP_InputField deletePasswordInput;
    bool Highlights => Session?.HighlightMoves ?? PlayerPrefs.GetInt("Offline.highlightMoves",1)!=0;
    bool Animations => Session?.ShowFinishers ?? PlayerPrefs.GetInt("Offline.finishers",1)!=0;

    void GameplayRows(float y)
    {
        PreferenceRow("Highlight playable tiles",y,Highlights,()=>{
            if(Session!=null)Session.ToggleHighlights();
            else {PlayerPrefs.SetInt("Offline.highlightMoves",Highlights?0:1);PlayerPrefs.Save();}
        });
        PreferenceRow("Tile animations",y-62,Animations,()=>{
            if(Session!=null)Session.ToggleFinishers();
            else {PlayerPrefs.SetInt("Offline.finishers",Animations?0:1);PlayerPrefs.Save();}
        });
        PreferenceRow("Sound effects",y-124,SoundOn,()=>{
            if(Session!=null)Session.ToggleSound();
            else {PlayerPrefs.SetInt("Offline.sound",SoundOn?0:1);PlayerPrefs.Save();}
        });
    }

    void CloseGameSettings()
    {
        gameSettings=false;
        Draw();
    }

    void GameSettingsScreen()
    {
        Box("Settings border",0,0,838,510,Brass);
        Box("Settings panel",0,0,830,502,Dark);
        Label("Gameplay settings",0,192,760,38,Gold,true);
        GameplayRows(110);
        Label(multiplayer?"Live play continues while settings are open.":"Saved on this device",0,-88,780,22,Mint);
        ActionButton("How to play",-148,-172,()=>{gameSettings=false;OpenHelp();});
        ActionButton("Done",148,-172,CloseGameSettings);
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
        if(deleteOpen){if(!deletingAccount){deleteOpen=false;deleteError=null;Draw();}return;}
        if(statsOpen){statsOpen=false;statsRequest++;Draw();return;}
        if(wardrobeOpen){ExitWardrobe();return;}
        if(savingLook)return;
        profileOpen=false;
        Draw();
    }

    async void ConfirmDeleteAccount()
    {
        if(deletingAccount || Session?.SignedIn!=true)return;
        string pwd=deletePasswordInput?deletePasswordInput.text:"";
        if(deletePasswordInput)deletePasswordInput.text="";
        if(string.IsNullOrEmpty(pwd)){deleteError="Enter your password to confirm.";Draw();return;}
        deletingAccount=true;
        deleteError=null;
        Draw();
        try{
            await Session.DeleteAccount(pwd);
            if(!this)return;
            deleteOpen=profileOpen=false;
            store?.Dispose();store=null;
            Session.Dispose();
            Game=null;roomId=null;selected=null;roomHint=null;
            walletVersion++;walletReady=loading=false;sets=effects=null;
            expired=waiting=rooms=multiplayer=showroom=false;
            confirm=editing=previewTheme=-1;
            coins=rubies=equipped=0;
            for(int i=0;i<4;i++)themes[i]=i;
            address=alias="";
            registering=false;
            BeginAccount();
            accountMessage="Your account has been permanently deleted.";
            Draw();
        }catch(System.Exception ex){
            if(this){
                deleteError=ex is System.InvalidOperationException?ex.Message:"Could not delete account. Try again.";
                Draw();
            }
        }finally{
            deletingAccount=false;
        }
    }

    void DeleteAccountScreen()
    {
        Box("Delete rim",0,0,760,540,Plum);
        Box("Delete panel",0,0,752,532,Dark);
        Label("Delete account",0,202,680,38,Gold,true);
        var warn=Label("This permanently removes your account, friends, wallet, and wardrobe. This cannot be undone.",0,124,660,22,Paper);
        warn.textWrappingMode=TextWrappingModes.Normal;
        warn.rectTransform.sizeDelta=new Vector2(660,64);
        deletePasswordInput=AccountField("Confirm password","",20,true);
        Label(deleteError??"Enter your current password to continue.",0,-84,680,21,deleteError!=null?Gold:Mint);
        HomeButton("Cancel",-165,-184,230,Velvet,Paper,deletingAccount?null:()=>{deleteOpen=false;deleteError=null;Draw();});
        HomeButton(deletingAccount?"Deleting...":"Permanently delete",145,-184,310,Plum,Paper,deletingAccount?null:ConfirmDeleteAccount);
    }

    void PreferenceRow(string title,float y,bool enabled,System.Action toggle)
    {
        Box(title,0,y,760,56,Velvet);
        Label(title,-90,y,520,24,Paper,true).alignment=TextAlignmentOptions.MidlineLeft;
        var btn=Box(title+" toggle",276,y,156,46,enabled?Mint:Dark);
        Click(btn,()=>{toggle();Draw();});
        Label(enabled?"On":"Off",276,y,148,22,enabled?Dark:Paper,true);
    }

    void ProfileScreen()
    {
        if(deleteOpen){DeleteAccountScreen();return;}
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
            Click(Box("Choose avatar "+i,x,18,116,116,i==Session.Avatar?Gold:Velvet),()=>{
                if(savingLook || loading)return;
                Session.ChooseAvatar(choice);
                if(Session.SignedIn && character?.Length==10){SaveCharacter(System.Array.Empty<int>(),0);return;}
                Draw();
            });
            Portrait(i,x,18,100,true);
        }
        GameplayRows(-76);
        if(Session.SignedIn) PreferenceRow("Daily reward popup",-262,Session.DailyReminders,Session.ToggleReminders);
        if(Session.SignedIn)
            HomeButton("Delete account",-252,-336,232,Plum,Paper,()=>{
                if(loading || submitting || savingLook)return;
                deleteOpen=true;deleteError=null;Draw();
            });
        else
            Label("Saved locally",-266,-336,204,21,Mint);
        var priv=Box("Profile privacy",-54,-336,112,50,Velvet);
        Click(priv,()=>Application.OpenURL(Session.LegalUrl("/privacy")));
        Label("Privacy",-54,-336,104,20,Mint,true);
        var terms=Box("Profile terms",64,-336,112,50,Velvet);
        Click(terms,()=>Application.OpenURL(Session.LegalUrl("/terms")));
        Label("Terms",64,-336,104,20,Mint,true);
        HomeButton(Session.SignedIn?"Sign out":"Sign in",254,-336,222,Gold,Dark,()=>{
            if(loading || submitting)return;
            if(savingLook)return;
            profileOpen=false;
            SwitchPlayer();
        });
    }
}
