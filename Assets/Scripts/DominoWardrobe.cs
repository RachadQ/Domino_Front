using UnityEngine;
using Newtonsoft.Json.Linq;
using System;

public sealed partial class LocalDominoTable
{
    static readonly string[] Features={"Skin tone","Hair","Hair color","Eyes","Facial hair","Glasses","Hat","Shirt","Pants","Shoes"};
    static readonly string[] Nations={"Classic","Barbados","Jamaica"};
    static readonly string[][] Choices={
        new[]{"Espresso","Walnut","Bronze","Honey","Sand","Peach"},
        new[]{"Bald","Short","Curls","Side part","Locs","Puffs"},
        new[]{"Black","Brown","Auburn","Blond","Silver"},
        new[]{"Brown","Hazel","Green","Blue"},
        new[]{"None","Mustache","Beard"},new[]{"None","Round","Shades"},
        new[]{"No hat","Barbados","Jamaica"},Nations,Nations,Nations
    };
    int[] character,clothing,gearPrices,draft;
    string gearCurrency="Coins";
    readonly int[][] seatLooks=new int[4][];
    bool wardrobeOpen,clothesTab,checkout,savingLook;
    string outfitNote;
    int winningSeat;
    int[] WinnerLook=>showroom?character:multiplayer?seatLooks[winningSeat]:winningSeat==0?character:null;

    DominoCharacter Character(int[] look,float x,float y,float height,bool head=false)
    {
        if(look==null || look.Length!=10)return null;
        var avatar=Node("Character",x,y,height,height).gameObject.AddComponent<DominoCharacter>();
        avatar.Configure(look,head);
        return avatar;
    }

    void ReadCharacter(JObject state)
    {
        character=state["character"]?.ToObject<int[]>();
        clothing=state["clothing"]?.ToObject<int[]>()??Array.Empty<int>();
        gearPrices=state["clothingPrices"]?.ToObject<int[]>();
        gearCurrency=(string)state["clothingCurrency"]??"Coins";
    }

    int ClothingPrice(int index)
    {
        int slot=index-6;
        if(slot<0 || draft[index]==0 || Array.IndexOf(clothing,slot*2+draft[index])>=0)return 0;
        return gearPrices[slot];
    }

    int OutfitTotal()
    {
        int sum=0;
        for(int i=6;i<10;i++)sum+=ClothingPrice(i);
        return sum;
    }

    void OpenWardrobe()
    {
        if(loading || !Session.SignedIn)return;
        if(!walletReady || gearPrices?.Length!=4){Notify("Wardrobe unavailable. Refreshing shop.");Wallet();return;}
        draft=character?.Length==10?(int[])character.Clone():new[]{2,2,0,0,0,0,0,0,0,0};
        checkout=clothesTab=false;
        outfitNote=null;
        wardrobeOpen=true;
        Draw();
    }

    void ExitWardrobe(){
        if(savingLook)return;
        if(checkout)checkout=false;else wardrobeOpen=false;
        Draw();
    }

    async void SaveCharacter(int[] look,int price)
    {
        if(savingLook || loading || Session?.SignedIn!=true)return;
        var source=Session;
        savingLook=true;
        outfitNote=null;
        Draw();
        try{
            var response=await source.Finishers("character",quote:new JObject{["price"]=price,["currency"]=gearCurrency},character:look);
            if(!this || Session!=source)return;
            ReadCharacter(response);
            coins=(int)response["coins"];
            rubies=(int)response["rubies"];
            checkout=wardrobeOpen=false;
            Notify(price==0?"Profile saved":"Outfit equipped   /   "+price+" "+gearCurrency+" spent");
        }catch(Exception){
            if(this && Session==source){
                checkout=false;
                outfitNote="Save unconfirmed. Refreshing your wardrobe.";
                Notify(outfitNote);
                Wallet();
            }
        }finally{
            savingLook=false;
            if(this && Session==source)Draw();
        }
    }

    void Wardrobe()
    {
        bool premium=gearCurrency=="Rubies";
        int balance=premium?rubies:coins;
        Box("Wardrobe trim",0,0,895,766,Brass);
        Box("Wardrobe",0,0,887,758,Dark);
        Label(checkout?"Confirm outfit":"My character",-170,323,490,38,Paper,true);
        Label(balance+" "+gearCurrency,260,323,280,28,Gold,true);
        Box("Dressing room",-258,29,318,488,Velvet);
        Box("Podium",-258,-152,232,25,Dark);
        Character(draft,-258,32,408);
        Label("Preview",-258,228,275,22,Mint,true);
        int total=OutfitTotal();
        if(checkout){
            Label("New clothing",161,225,480,30,Paper,true);
            int line=0;
            for(int i=6;i<10;i++)if(ClothingPrice(i)>0)
                Label(Nations[draft[i]]+" "+Features[i]+"    "+ClothingPrice(i)+" "+gearCurrency,161,145-58*line++,492,24,Mint);
            Label("Balance after purchase   "+(balance-total),161,-158,490,25,Gold,true);
        }else{
            HomeButton("Appearance",40,242,236,clothesTab?Velvet:Gold,clothesTab?Paper:Dark,()=>{if(!savingLook){clothesTab=false;Draw();}});
            HomeButton("Clothing",292,242,229,clothesTab?Gold:Velvet,clothesTab?Dark:Paper,()=>{if(!savingLook){clothesTab=true;Draw();}});
            for(int i=clothesTab?6:0;i<(clothesTab?10:6);i++){
                int index=i;
                float y=clothesTab?148-98*(i-6):162-66*i;
                Label(Features[i],16,y,200,23,Mint,true);
                Label(Choices[i][draft[i]],250,y,170,24,Paper,true);
                if(clothesTab)Label(ClothingPrice(i)>0?ClothingPrice(i)+" "+gearCurrency:draft[i]==0?"Free":"Owned",250,y-33,186,19,Gold);
                for(int k=-1;k<=1;k+=2){
                    int dir=k;
                    HomeButton(dir<0?"<":">",250+dir*123,y,60,Velvet,Gold,()=>{
                        if(savingLook || loading)return;
                        int n=Choices[index].Length;
                        draft[index]=(draft[index]+n+dir)%n;
                        outfitNote=null;Draw();
                    });
                }
            }
        }
        Label(outfitNote??(total>balance?"Not enough "+gearCurrency+". Choose another outfit.":"Only new clothing costs "+gearCurrency+"."),0,-243,820,22,Mint);
        HomeButton(checkout?"Back":"Cancel",-245,-318,245,Velvet,Paper,ExitWardrobe);
        HomeButton(savingLook?"Saving...":total==0?"Save character":(checkout?"Buy & wear   ":"Review   ")+total+" "+gearCurrency,
            154,-318,436,total>balance?Velvet:Gold,total>balance?Mint:Dark,()=>{
                if(total>balance || savingLook || loading || !walletReady)return;
                if(total>0 && !checkout){checkout=true;Draw();return;}
                SaveCharacter((int[])draft.Clone(),total);
            });
    }
}
