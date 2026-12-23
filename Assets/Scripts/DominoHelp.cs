using TMPro;
using UnityEngine;

public sealed partial class LocalDominoTable
{
    bool helpOpen;
    int helpPage;

    void OpenHelp()
    {
        if (loading || finishing) return;
        helpOpen = true;
        helpPage = 0;
        Draw();
    }

    void CloseHelp()
    {
        helpOpen = false;
        Draw();
    }

    void HelpScreen()
    {
        Box("Help rim", 0, 0, 868, 748, Brass);
        Box("Help panel", 0, 0, 860, 740, Dark);
        Label("How to play   /   Cut-Throat", -90, 308, 620, 34, Gold, true);
        HomeButton("Done", 318, 308, 160, Mint, Dark, CloseHelp);

        HomeButton("Rules", -155, 228, 280, helpPage == 0 ? Gold : Velvet, helpPage == 0 ? Dark : Paper, () => { helpPage = 0; Draw(); });
        HomeButton("Modes & Shop", 155, 228, 280, helpPage == 1 ? Gold : Velvet, helpPage == 1 ? Dark : Paper, () => { helpPage = 1; Draw(); });

        string[] lines = helpPage == 0
            ? new[]
            {
                "GOAL: First player to reach 6 round wins takes the match. Anyone finishing with 0 wins gets 'sixed'.",
                "OPENING: On round 1, the highest double opens (Double-6 in 4-player games). Round winners open the next round with any tile.",
                "PLAYING: Match either open end of the board. Tap or drag a highlighted tile to place it.",
                "4-PLAYER BLOCK vs DRAW: 4-player rooms deal all 28 tiles (pass if blocked). 2-3 player rooms draw from stock until a tile fits.",
                "LOCKED BOARD: If no one can play, the lowest pip total wins ONLY if they already have 1+ win; with 0 wins the round is void."
            }
            : new[]
            {
                "QUICK MATCH & BLITZ: Public 4-player block rooms with zero bots. Quick Match gives 5 min/turn; Blitz gives 60 sec/turn.",
                "PRIVATE ROOMS & FRIENDS: Host 2, 3, or 4 player rooms with custom turn timers (1 min up to 1 day), copy the room code, or invite friends.",
                "MY TABLES: Switch between all your active or waiting live rooms anytime from Home or Lobby.",
                "COINS & RUBIES: Earn Coins from completed rounds (+bonus for wins) and Daily Sign-in. Unlock themes, outfits, and finishers in Shop.",
                "CUSTOM AVATAR: Signed-in players can customize skin, hair, and outfits in Profile -> Character & clothes; finishers feature your look."
            };

        for (int i = 0; i < lines.Length; i++)
        {
            float y = 130 - i * 98;
            Box("Rule row " + i, 0, y, 790, 84, Velvet);
            var text = Label(lines[i], 0, y, 756, 21, Paper);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.sizeDelta = new Vector2(756, 76);
            text.enableAutoSizing = true;
            text.fontSizeMin = 15;
            text.fontSizeMax = 21;
        }
        Label("Press Esc or Done to return", 0, -326, 760, 20, Mint);
    }
}
