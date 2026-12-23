using System;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class LocalDominoTable
{
    RectTransform chatPanel;
    TMP_InputField chatInput;
    TextMeshProUGUI history,chatStatus;
    string chatRoom;
    float nextChat;
    bool sending,reading;

    void ChatButton(float x,float y)
    {
        Click(Box("Room chat",x,y,136,54,Mint),OpenChat);
        Label("Chat",x,y,130,26,Dark,true);
        if(chatPanel) chatPanel.SetAsLastSibling();
    }

    void CloseChat()
    {
        if(chatPanel) Destroy(chatPanel.gameObject);
        chatPanel=null;
    }

    void TickChat()
    {
        if(!chatPanel)return;
        if(Session==null || Session.Id!=chatRoom || home || expired || (!waiting && (rooms || !multiplayer))){
            CloseChat();
            return;
        }
        chatPanel.localScale=root.localScale;

        if(!sending && !reading && Time.unscaledTime>=nextChat) FetchChat();
    }

    void OpenChat()
    {
        if(chatPanel || Session?.Id==null)return;
        chatRoom=Session.Id;
        chatPanel=Node("Room conversation",0,0,840,760);
        chatPanel.SetParent(canvas,false);
        chatPanel.localScale=root.localScale;
        counter=chatPanel;
        Box("Shade",0,0,10000,10000,new Color(0,0,0,.65f)).raycastTarget=true;
        Box("Chat border",0,0,840,760,Gold);
        Box("Chat panel",0,0,834,754,Dark);
        Label("ROOM CHAT",0,328,360,32,Gold,true);
        Click(Box("Report chat",-316,328,152,58,Plum),ReportRoomChat);
        Label("Report",-316,328,146,23,Paper,true);
        Click(Box("Close chat",322,328,140,58,Mint),CloseChat);
        Label("Close",322,328,136,24,Dark,true);
        history=Label("",0,95,752,26,Paper);
        history.rectTransform.sizeDelta=new Vector2(752,376);
        history.alignment=TextAlignmentOptions.BottomLeft;
        history.richText=false;
        history.parseCtrlCharacters=false;
        history.textWrappingMode=TextWrappingModes.Normal;
        history.overflowMode=TextOverflowModes.Page;
        ActionButton("Older",-260,-140,()=>history.pageToDisplay=Math.Max(1,history.pageToDisplay-1));
        ActionButton("Newer",260,-140,()=>history.pageToDisplay=Math.Min(Math.Max(1,history.textInfo.pageCount),history.pageToDisplay+1));
        chatStatus=Label("Connecting...",0,-141,270,20,Mint);
        chatInput=AccountField("Message","",-264);
        chatInput.characterLimit=160;
        chatInput.onSubmit.AddListener(_=>SendChat());
        ActionButton("Send",0,-337,SendChat);
        counter=null;
        reading=sending=false;
        FetchChat();
        chatInput.ActivateInputField();
    }

    bool reportingChat;
    async void ReportRoomChat()
    {
        if(reportingChat || !chatPanel || Session==null || string.IsNullOrEmpty(chatRoom))return;
        reportingChat=true;
        if(chatStatus) chatStatus.text="Submitting report...";
        try{
            bool ok=await Session.ReportChat(chatRoom,"Inappropriate chat");
            if(chatPanel && chatStatus) chatStatus.text=ok?"Report submitted":"Already reported";
        }catch(Exception){
            if(chatPanel && chatStatus) chatStatus.text="Report failed";
        }finally{
            reportingChat=false;
        }
    }

    void SendChat()
    {
        if(!sending && !string.IsNullOrWhiteSpace(chatInput.text)) FetchChat(chatInput.text);
    }

    int chatRequest;
    async void FetchChat(string text=null)
    {
        int request=++chatRequest;
        reading=true;
        sending=text!=null;
        if(sending) chatStatus.text="Sending...";
        try{
            var messages=await Session.RoomChat(chatRoom,text);
            if(!chatPanel || request!=chatRequest)return;
            bool latest=sending || history.pageToDisplay>=history.textInfo.pageCount;
            string lines=messages.Count==0?"Start the conversation":string.Join("\n",messages.Select(m=>(string)m["name"]+"   "+(string)m["text"]));
            if(history.text!=lines){
                history.text=lines;
                history.ForceMeshUpdate();
                if(latest) history.pageToDisplay=Math.Max(1,history.textInfo.pageCount);
            }
            if(sending && chatInput.text==text) chatInput.text="";
            chatStatus.text=messages.Count+" recent";
        }catch(Exception){
            if(chatPanel && request==chatRequest) chatStatus.text=sending?"Send failed":"Reconnecting...";
        }finally{
            if(request==chatRequest){
                sending=reading=false;
                nextChat=Time.unscaledTime+2;
            }
        }
    }
}
