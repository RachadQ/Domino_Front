using System;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;

// Four-seat block dominoes, matching the cutthroat round and lock rules.
public sealed class CutthroatMatch
{
    readonly Random random;
    public readonly List<Domino>[] Hands = new List<Domino>[4];
    public readonly List<Domino> Board = new List<Domino>();
    public readonly int[] Wins = new int[4];
    public int Seats {get;private set;}=4;
    public int Stock {get;private set;}
    public int OpeningLeft {get;private set;}=6;
    public int OpeningRight {get;private set;}=6;
    public int Turn { get; private set; }
    public int Round { get; private set; }
    public bool Finished { get; private set; }
    public int Winner { get; private set; } = -1;
    public bool MatchOver => Winner >= 0 && Wins[Winner] == 6;
    public int Left => Board[0].left;
    public int Right => Board[Board.Count-1].right;

    readonly int[] counts = new int[4];
    public int Count(int seat) => random==null ? counts[seat] : Hands[seat].Count;

    // Practice games keep opponents' tiles on the server.
    public CutthroatMatch(JObject state)
    {
        var players = (JArray)state["players"];
        Seats=players.Count;
        if(Seats<2 || Seats>4)throw new FormatException("Expected two to four seats");
        Stock=(int?)state["stockCount"]??0;
        OpeningLeft=(int?)state["openingLeft"]??6;
        OpeningRight=(int?)state["openingRight"]??6;
        int local=(int?)state["viewerIndex"]??0;
        Round = (int)state["roundNumber"];
        Turn = ((int)state["currentTurnIndex"]+Seats-local)%Seats;
        Finished = (string)state["phase"]=="round_end";
        var seats = new Dictionary<string,int>();
        for (int i=0;i<Seats;i++)
        {
            var p = players[(i+local)%Seats];
            seats.Add((string)p["userId"],i);
            Hands[i] = new List<Domino>();
            counts[i] = (int)p["count"];
            Wins[i] = (int)p["wins"];
        }
        string winner = (string)state["lastRoundWinnerUserId"];
        Winner = winner==null ? -1 : seats[winner];
        foreach (var t in players[local]["hand"]) Hands[0].Add(new Domino((int)t["left"],(int)t["right"]));
        foreach (var t in state["board"])
            Board.Add(new Domino((int)t["left"],(int)t["right"],seats[(string)t["playedBy"]].ToString()));
    }

    public CutthroatMatch(int? seed = null)
    {
        random = seed.HasValue ? new Random(seed.Value) : new Random();
        for (int i=0; i<4; i++) Hands[i] = new List<Domino>();
        Deal();
    }

    public void Deal()
    {
        if (Round > 0 && (!Finished || MatchOver)) return;
        Round++;
        Finished = false;
        Board.Clear();
        foreach (var hand in Hands) hand.Clear();
        var deck = new List<Domino>();
        for (int a=0; a<=6; a++)
            for (int b=a; b<=6; b++) deck.Add(new Domino(a,b));
        Turn = Winner;
        for (int i=27; i>=0; i--)
        {
            int j = random.Next(i+1);
            var tile = deck[j];
            deck[j] = deck[i];
            Hands[i%4].Add(tile);
            if (Winner < 0 && tile.left == 6) Turn = i%4;
        }
    }

    public bool Fits(Domino tile, bool left)
    {
        if (Finished || tile == null) return false;
        if (Board.Count == 0) return Winner >= 0 || (tile.left == OpeningLeft && tile.right == OpeningRight);
        return tile.Contains(left ? Left : Right);
    }

    public bool CanPlay(int seat) => Hands[seat].Exists(t => Fits(t,true) || Fits(t,false));

    public bool Move(Domino tile, bool left)
    {
        if (Finished) return false;
        if (tile == null)
        {
            if (CanPlay(Turn)) return false;
        }
        else
        {
            if (!Fits(tile,left) || !Hands[Turn].Remove(tile)) return false;
            if (Board.Count > 0 && (left ? tile.right != Left : tile.left != Right))
                tile = tile.Flipped();
            // Record the player after orientation, since Flipped creates a fresh tile.
            tile.ownerId = Turn.ToString();
            if (left) Board.Insert(0,tile);
            else Board.Add(tile);
            if (Hands[Turn].Count == 0) End(Turn);
            else if (!CanPlay(0) && !CanPlay(1) && !CanPlay(2) && !CanPlay(3))
            {
                int low = int.MaxValue, best = 0;
                for (int i=0; i<4; i++)
                {
                    int sum = 0;
                    foreach (var t in Hands[i]) sum += t.left + t.right;
                    if (sum < low) { best = i; low = sum; }
                }
                End(Wins[best] > 0 ? best : -1);
            }
        }
        if (!Finished) Turn = (Turn+1)%4;
        return true;
    }

    void End(int seat)
    {
        Finished = true;
        Winner = seat;
        if (seat >= 0) Wins[seat]++;
    }

    public Domino Pick()
    {
        Domino best = null;
        foreach (var t in Hands[Turn])
            if ((Fits(t,true) || Fits(t,false)) &&
                (best == null || t.left+t.right > best.left+best.right)) best = t;
        return best;
    }
}
