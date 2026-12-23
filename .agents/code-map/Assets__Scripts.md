# Assets/Scripts

- `DominoGameController.cs` opens the table. `LocalDominoTable.cs` handles rooms, hand selection, board rendering and server updates.
- `DominoSession.cs` handles HTTP, WebSocket notifications and reconnection. `CutthroatMatch.cs` maps seats and evaluates playable tiles.
- `DominoArt.cs` provides tile faces and cached theme backs. Opponent racks use only public counts and theme IDs. `DominoMerchantShop.cs` and `DominoFinishers.cs` handle previews and purchases. `DominoImpact.cs` renders effects. `RubyStore.cs` connects to mobile stores.
- When present, `DominoAccount.cs` and `DominoHome.cs` extend the same table component with sign-in, recovery and daily claims.
- `DominoRecap.cs` displays missed plays and highlights forced skips. `DominoSession.MarkSeen` acknowledges the displayed snapshot.
- `DominoPlacement.cs` binds rack clicks and drags, draws legal targets and validates placement before calling Play.
- `DominoFriends.cs` manages friend codes, requests, invites and group navigation. `DominoSession.Friends` calls the authenticated Friends API.
- LocalDominoTable.cs renders the lobby, Blitz countdown, stock and seat counts. DominoSession.cs joins and cancels Quick Match. CutthroatMatch.cs rotates two to four seats.
- DominoChat.cs renders room chat in the lobby and at the table. DominoSession.RoomChat reads and sends messages.
- DominoHome.DailyPopup (LocalDominoTable) offers the first daily claim on Home. DominoSession.ShouldShowDaily checks the account and server reset period. DominoFinishers.Wallet refreshes claim state.
- DominoProfile.cs renders the Home profile header and settings screen. DominoSession stores the avatar and animation and reminder preferences per local profile.
- DominoFinishers.cs pairs PlaceTile and Slam under one equipped effect ID. DominoDrop.cs draws the aircraft, jumper and elemental trails.
- DominoToasts.cs displays non-blocking turn alerts, daily claim and reset notices, and incoming friend requests and room invites.
- DominoSuperSlam.cs stages the five-second Super Slam (effect 3). DominoBreak.cs draws the fractured table and debris. DominoSession requests the four-pack catalog.
- DominoRoof.cs times four strikes of the winning tile with RaiseTheRoof.wav. DominoCrowd.cs draws the reacting players. The five-pack catalog adds Raise the Roof (4).
- FrameChain reuses DrawBoard tile positions, rotations, themes and winning end in Super Slam. Raise the Roof animates the original landingFace directly on the live table.
- DominoDeal.cs animates public seat counts and the private hand at each fresh round. DominoWardrobe.cs manages character editing and purchase confirmation. DominoCharacter.cs renders skin, hair, accessories and clothing on Home, seats and finishers.
- DominoProfile.cs opens DominoStats.cs (OpenStats, StatsScreen) via DominoSession.ProfileStats for mode records and rankings.
