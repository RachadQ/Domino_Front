using UnityEngine;
using TMPro;

public sealed partial class LocalDominoTable
{
    bool accountScreen, registering, submitting;
    string gameEndpoint, accountMessage, address="", alias="";
    TMP_InputField passwordInput;

    TMP_InputField AccountField(string title,string initial,float y,bool secret=false)
    {
        Label(title,0,y+52,620,21,Mint,true);
        var box=Box(title+" field",0,y,610,62,Paper);
        box.raycastTarget=true;
        var viewport=Node("Text area",0,0,572,56);
        viewport.SetParent(box.rectTransform,false);
        viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        var text=Label("",0,0,570,27,Dark);
        text.rectTransform.SetParent(viewport,false);
        text.alignment=TextAlignmentOptions.MidlineLeft;
        text.richText=false;
        text.textWrappingMode=TextWrappingModes.NoWrap;
        var field=box.gameObject.AddComponent<TMP_InputField>();
        field.targetGraphic=box;
        field.textViewport=viewport;
        field.textComponent=text;
        field.richText=false;
        field.characterLimit=secret?72:254;
        if(secret) field.contentType=TMP_InputField.ContentType.Password;
        field.text=initial;
        return field;
    }

    void AccountScreen()
    {
        Box("Border",0,0,740,780,Gold);
        Box("Account panel",0,0,734,774,Dark);
        Label(Application.productName,0,336,640,22,Gold,true);
        Label(registering?"Create account":"Sign in",0,276,630,44,Paper,true);
        if(registering) AccountField("Display name",alias,165).onValueChanged.AddListener(value=>alias=value);
        AccountField("Email",address,registering?51:120).onValueChanged.AddListener(value=>address=value);
        passwordInput=AccountField(registering?"Password  /  12 or more characters":"Password","",registering?-63:-1,true);
        if(!registering) RecoveryLink("Forgot password?",0,true);
        var note=Label(accountMessage??"Your collection and progress follow your account.",0,-138,700,19,Mint);
        note.enableAutoSizing=true;
        note.fontSizeMin=13;
        ActionButton(submitting?"Please wait":registering?"Register":"Sign in",0,-200,()=>SubmitAccount());
        ActionButton(registering?"Sign in":"Register",-147,-290,()=>{
            if(submitting)return;
            registering=!registering;accountMessage=null;Draw();
        });
        ActionButton("Guest",147,-290,()=>{if(!submitting) EnterTable();});
        if(Session!=null){
            var priv=Box("Privacy link",-96,-354,170,34,Velvet);
            Click(priv,()=>Application.OpenURL(Session.LegalUrl("/privacy")));
            Label("Privacy Policy",-96,-354,162,17,Mint,true);
            var terms=Box("Terms link",96,-354,170,34,Velvet);
            Click(terms,()=>Application.OpenURL(Session.LegalUrl("/terms")));
            Label("Terms of Service",96,-354,162,17,Mint,true);
        }
    }

    void RecoveryLink(string title,float x,bool reset)
    {
        Click(Box(title,x,-86,303,48,new Color32(18,65,67,255)),()=>RequestEmail(reset));
        Label(title,x,-86,295,22,Gold,true);
    }

    async void RequestEmail(bool reset)
    {
        if(submitting)return;
        if(string.IsNullOrWhiteSpace(address)){
            accountMessage="Enter your email above first.";
            Draw();
            return;
        }
        var session=Session;
        submitting=true;
        accountMessage="Requesting email...";
        Draw();
        try { accountMessage=await session.RequestEmail(address.Trim(),reset); }
        catch(System.Exception ex) {
            accountMessage=ex is System.InvalidOperationException ? ex.Message : "Could not contact the account service.";
        }
        finally { submitting=false; if(this && Session==session && accountScreen) Draw(); }
    }

    async void SubmitAccount()
    {
        if(submitting)return;
        submitting=true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(registering ? "[Domino Auth] Register pressed" : "[Domino Auth] Sign in pressed");
#endif
        var password=passwordInput.text;
        passwordInput.text="";
        var session=Session;
        try {
            var request=session.SignIn(registering,address.Trim(),password,alias.Trim());
            password="";
            Draw();
            await request;
            if(!this || Session!=session)return;
            if(session.SignedIn) {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log("[Domino Auth] Session received. Opening table.");
#endif
                EnterTable();
            }
            else {
                registering=false;
                accountMessage="Check your email to activate your account, then sign in.";
            }
        }
        catch(System.Exception ex) {
            if(!this || Session!=session)return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning($"[Domino Auth] Failed: {ex.GetType().Name} ({ex.GetBaseException().GetType().Name})");
#endif
            accountMessage=ex is System.InvalidOperationException ? ex.Message : "Could not reach the sign-in service.";
        }
        finally { submitting=false; if(this && accountScreen) Draw(); }
    }

    async void SwitchPlayer()
    {
        if(Session==null || submitting || Session.Busy || loading || store?.Busy==true)return;
        submitting=true;
        try { await Session.Logout(); }
        catch(System.Exception) { roomHint="Could not sign out. Retry when connected.";Draw();return; }
        finally { submitting=false; }
        if(!this)return;
        store?.Dispose();store=null;
        Session.Dispose();
        Game=null; roomId=null; selected=null; roomHint=null;
        walletVersion++; walletReady=loading=false;sets=effects=null;
        expired=waiting=rooms=multiplayer=showroom=false;
        confirm=editing=previewTheme=-1;
        coins=rubies=equipped=0;
        for(int i=0;i<4;i++) themes[i]=i;
        address=alias="";
        registering=false;
        BeginAccount();
    }

    void BeginAccount()
    {
        friendsOpen=addingFriend=fetchingFriends=inviteAfterHost=false;
        helpOpen=inboxOpen=deleteOpen=false;
        enteredCode="";
        nextFriends=alerts=0;
        directory=null;
        home=claimed=false;
        schedule=null;
        resetTime=0;
        accountMessage=error=null;
        Session=new DominoSession(gameEndpoint,ApplyServer,message=>{error=message;Draw();});
        accountScreen=true;
        Draw();
    }

    void EnterTable()
    {
        accountScreen=false;
        Draw();
        string invite=DominoSession.Option("-dominoRoom");
        if(invite=="host")Session.Request("host");
        else if(System.Text.RegularExpressions.Regex.IsMatch(invite,"^[a-f0-9]{24}$"))Session.Request("join",room:invite);
        else GoHome();
    }
}
