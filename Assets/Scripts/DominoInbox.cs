using System;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;

public sealed partial class LocalDominoTable
{
    bool inboxOpen, inboxLoading, inboxFailed;
    int inboxRequest, inboxPage;
    JArray inboxGames;

    async void OpenInbox()
    {
        if (Session == null || loading || finishing) return;
        var source = Session;
        int req = ++inboxRequest;
        inboxOpen = true;
        inboxLoading = true;
        inboxFailed = false;
        inboxPage = 0;
        Draw();
        try
        {
            var list = await source.Inbox();
            if (!this || req != inboxRequest || source != Session) return;
            var active = new JArray();
            foreach (var g in list)
            {
                string status = (string)g["status"];
                bool isPractice = (bool?)g["practice"] ?? false;
                if (!isPractice && (status == "in_progress" || status == "waiting"))
                    active.Add(g);
            }
            inboxGames = active;
        }
        catch (Exception)
        {
            if (this && req == inboxRequest) inboxFailed = true;
        }
        finally
        {
            if (this && req == inboxRequest)
            {
                inboxLoading = false;
                Draw();
            }
        }
    }

    void CloseInbox()
    {
        inboxOpen = false;
        inboxRequest++;
        Draw();
    }

    void InboxScreen()
    {
        Box("Inbox rim", 0, 0, 868, 756, Brass);
        Box("Inbox panel", 0, 0, 860, 748, Dark);
        Label("My live tables", -165, 312, 480, 36, Gold, true);
        HomeButton("Refresh", 142, 312, 166, Velvet, Paper, inboxLoading ? null : OpenInbox);
        HomeButton("Done", 322, 312, 152, Mint, Dark, CloseInbox);

        if (inboxLoading)
        {
            Label("Loading your active rooms...", 0, 20, 760, 28, Mint);
            return;
        }
        if (inboxFailed)
        {
            Label("Could not load your active tables.", 0, 44, 760, 28, Paper);
            HomeButton("Retry", 0, -42, 220, Gold, Dark, OpenInbox);
            return;
        }
        if (inboxGames == null || inboxGames.Count == 0)
        {
            Label("No active or waiting live rooms.", 0, 48, 760, 28, Paper, true);
            Label("Start a Quick Match, Blitz, or Private room from Lobby.", 0, -4, 760, 22, Mint);
            HomeButton("Open Lobby", 0, -92, 260, Gold, Dark, () =>
            {
                inboxOpen = false;
                home = false;
                rooms = true;
                Draw();
            });
            return;
        }

        const int perPage = 5;
        int totalPages = Mathf.Max(1, (inboxGames.Count + perPage - 1) / perPage);
        inboxPage = Mathf.Clamp(inboxPage, 0, totalPages - 1);
        int start = inboxPage * perPage;
        int end = Mathf.Min(inboxGames.Count, start + perPage);

        for (int i = start; i < end; i++)
        {
            var g = (JObject)inboxGames[i];
            int row = i - start;
            float y = 200 - row * 106;
            string id = (string)g["_id"];
            string status = (string)g["status"];
            bool myTurn = (bool?)g["myTurn"] ?? false;
            bool isQuick = (bool?)g["quick"] ?? false;
            int seconds = (int?)g["turnSeconds"] ?? 86400;
            int round = (int?)g["roundNumber"] ?? 0;
            int count = (int?)g["playersCount"] ?? 1;
            int cap = (int?)g["maxPlayers"] ?? 4;
            var opps = g["opponentNames"]?.ToObject<string[]>() ?? Array.Empty<string>();
            string versus = opps.Length > 0 ? "vs " + string.Join(", ", opps) : "Waiting for opponents";
            string tag = isQuick ? (seconds == 60 ? "Blitz" : "Quick") : "Private";
            string detail = status == "waiting"
                ? tag + "   /   " + count + " of " + cap + " seated"
                : tag + "   /   Round " + round;

            Box("Inbox row " + row, 0, y, 796, 92, Velvet);
            var badge = Box("Badge " + row, -310, y, 148, 42, myTurn ? Gold : status == "waiting" ? Mint : Dark);
            Label(myTurn ? "YOUR TURN" : status == "waiting" ? "WAITING" : "LIVE", -310, y, 142, 18,
                myTurn || status == "waiting" ? Dark : Mint, true);

            var title = Label(versus, -12, y + 17, 420, 23, Paper, true);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.richText = false;
            title.overflowMode = TextOverflowModes.Ellipsis;

            var sub = Label(detail, -12, y - 18, 420, 19, Mint);
            sub.alignment = TextAlignmentOptions.MidlineLeft;

            HomeButton(id == Session.Id ? "Current" : "Open", 304, y, 152, myTurn ? Gold : Mint, Dark, () =>
            {
                inboxOpen = false;
                home = false;
                rooms = false;
                Session.OpenRoom(id);
                Draw();
            });
        }

        if (totalPages > 1)
        {
            HomeButton("< Prev", -220, -322, 160, Velvet, Paper, () => { inboxPage = Mathf.Max(0, inboxPage - 1); Draw(); });
            Label("Page " + (inboxPage + 1) + " of " + totalPages, 0, -322, 220, 21, Mint, true);
            HomeButton("Next >", 220, -322, 160, Velvet, Paper, () => { inboxPage = Mathf.Min(totalPages - 1, inboxPage + 1); Draw(); });
        }
        else
        {
            Label(inboxGames.Count + (inboxGames.Count == 1 ? " active room" : " active rooms"), 0, -322, 420, 20, Mint);
        }
    }
}
