using UnityEngine;
using Newtonsoft.Json.Linq;

public sealed partial class LocalDominoTable
{
    bool friendsOpen, addingFriend, fetchingFriends, inviteAfterHost;
    JObject directory;
    float nextFriends;
    int friendPage, alerts;
    string friendNote, enteredCode="", removing;

    void FriendsTick()
    {
        if(Session?.SignedIn!=true || addingFriend || fetchingFriends || submitting || removing!=null ||
            Time.unscaledTime<nextFriends)return;
        if(friendsOpen || ((home || waiting) && !showroom && editing<0)) FetchFriends();
    }

    async void FetchFriends(string action=null,string code=null,string room=null)
    {
        if(fetchingFriends || Session?.SignedIn!=true)return;
        var source=Session;
        fetchingFriends=true;
        try {
            var result=await source.Friends(action,code,room);
            if(!this || source!=Session)return;
            bool changed=!JToken.DeepEquals(result,directory);
            if(changed)FriendNotice(directory,result);
            directory=result;
            alerts=0;
            foreach(var row in directory["entries"])
                if((bool?)row["invited"]==true || (string)row["status"]=="request")alerts++;
            if(action!=null){
                friendPage=0;
                friendNote=action=="request"?"Friend request sent":action=="accept"?"Friend added":
                    action=="invite"?"Group invite sent":action=="decline"?"Invitation declined":"List updated";
                enteredCode="";
                addingFriend=false;
            }
            if(!addingFriend && (changed || action!=null) && (friendsOpen || home || waiting) && !finishing)Draw();
        } catch(System.Exception ex){
            if(!this || source!=Session)return;
            friendNote=ex is System.InvalidOperationException?ex.Message:"Unable to update friends. Try Refresh.";
            if(friendsOpen)Draw();
        } finally {
            if(source==Session){fetchingFriends=false;nextFriends=Time.unscaledTime+(friendsOpen?6:15);}
        }
    }

    void OpenFriends()
    {
        if(Session==null || Session.Busy || loading)return;
        friendsOpen=true;
        friendNote=removing=null;
        addingFriend=false;
        friendPage=0;
        Draw();
        FetchFriends();
    }

    void FriendButton(string label,float x,float y,float width,UnityEngine.Events.UnityAction action,bool primary=false)
    {
        HomeButton(label,x,y,width,primary?Gold:new Color32(28,83,83,255),primary?Dark:Paper,action);
    }

    void FriendsScreen()
    {
        Box("Friends frame",0,0,890,772,Brass);
        Box("Friends panel",0,0,882,764,Dark);
        Label("Friends",-300,322,250,44,Paper,true);
        FriendButton("Back",339,320,147,()=>{friendsOpen=addingFriend=false;removing=null;Draw();});
        if(!Session.SignedIn){
            Label("Sign in to add friends and receive group invites.",0,54,820,28,Mint);
            ActionButton("Sign in",0,-55,SwitchPlayer);
            return;
        }
        var myCode=(string)directory?["code"];
        if(myCode!=null)FriendButton("Copy  "+myCode,30,320,356,()=>{
            GUIUtility.systemCopyBuffer=myCode;friendNote="Your friend code was copied";Draw();
        });
        if(addingFriend){
            var input=AccountField("Friend code",enteredCode,95);
            input.characterLimit=12;
            input.onValueChanged.AddListener(value=>enteredCode=value);
            FriendButton("Paste",-219,-5,175,()=>{enteredCode=(GUIUtility.systemCopyBuffer??"").Trim();Draw();});
            FriendButton("Send request",118,-5,350,()=>FetchFriends("request",enteredCode),true);
            FriendButton("Cancel",0,-125,200,()=>{addingFriend=false;friendNote=null;Draw();});
        } else {
            FriendButton("Add friend",-295,227,231,()=>{addingFriend=true;friendNote=null;Draw();},true);
            FriendButton("Refresh",-66,227,178,()=>{friendNote=null;FetchFriends();Draw();});
            var group=(string)directory?["group"];
            if(waiting || group!=null)FriendButton(waiting?"To room   "+seated+"/"+capacity:"Return to group",225,227,348,()=>{
                if(Session.Busy)return;
                friendsOpen=home=false;
                if(waiting)Session.Refresh();else Session.Request("join",room:group);
                Draw();
            },true);
            else FriendButton("Start group",225,227,348,()=>{
                if(Session.Busy || loading || fetchingFriends || directory==null)return;
                inviteAfterHost=true;
                friendsOpen=home=false;
                Session.Request("host",seconds:duration);
                Draw();
            },true);
            var rows=directory?["entries"] as JArray;
            int count=rows?.Count??0;
            friendPage=Mathf.Clamp(friendPage,0,Mathf.Max(0,(count-1)/4));
            if(count==0){
                Label(directory==null?"Loading friends...":"Play with your friends",0,5,810,34,Paper,true);
                Label("Share your code or add a friend using theirs.",0,-55,820,25,Mint);
            }
            for(int i=0;i<4 && i+friendPage*4<count;i++)FriendRow(rows[i+friendPage*4],133-i*92);
            if(friendPage>0)FriendButton("Previous",-295,-305,198,()=>{friendPage--;Draw();});
            if((friendPage+1)*4<count)FriendButton("Next",295,-305,198,()=>{friendPage++;Draw();});
            if(count>4)Label("Page "+(friendPage+1)+" / "+((count+3)/4),0,-305,280,21,Mint);
        }
        Label(friendNote??(waiting?"Invite friends, then return to the room to start.":"Join a friend’s open table or start a four-player group."),
            0,-222,854,21,Gold);
    }

    void FriendRow(JToken row,float y)
    {
        string code=(string)row["code"],name=(string)row["name"],status=(string)row["status"],room=(string)row["room"];
        bool invite=(bool?)row["invited"]==true;
        Box("Friend "+code,0,y,826,84,new Color32(13,54,58,255));
        Label(name,-235,y+14,344,25,Paper,true);
        string info=status=="request"?"Friend request":status=="sent"?"Request sent":
            room!=null?(invite?"Group invite":"Open table")+"   "+row["seats"]+"/"+row["capacity"]+"   "+
                ((int)row["seconds"]==86400?"1 day":(int)row["seconds"]==3600?"1 hour":"5 min"):code;
        Label(info,-235,y-18,344,19,invite?Gold:Mint);
        if(removing==code){
            FriendButton("Remove?",89,y,202,()=>{removing=null;FetchFriends("remove",code);},true);
            FriendButton("Cancel",303,y,188,()=>{removing=null;Draw();});
            return;
        }
        if(status!="friend"){
            if(status=="request")FriendButton("Accept",89,y,202,()=>FetchFriends("accept",code),true);
            FriendButton(status=="sent"?"Cancel":"Decline",303,y,188,()=>FetchFriends("cancel",code));
            return;
        }
        bool inGroup=false;
        if(waiting && row["shared"] is JArray shared)
            foreach(var id in shared)if((string)id==roomId)inGroup=true;
        if(room!=null)FriendButton("Join",19,y,140,()=>{
            if(Session.Busy)return;
            friendsOpen=home=false;
            Session.Request("join",room:room);
            Draw();
        },true);
        if(invite)FriendButton("Decline",200,y,178,()=>FetchFriends("decline",code,room));
        else if(inGroup)Label("In group",198,y,163,22,Mint,true);
        else if(waiting && seated<capacity){
            if((string)row["sentRoom"]==roomId)Label("Invited",200,y,160,22,Mint,true);
            else FriendButton("Invite",195,y,169,()=>FetchFriends("invite",code,roomId),true);
        }
        FriendButton("-",354,y,80,()=>{removing=code;Draw();});
    }
}
