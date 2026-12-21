# Assets/Scripts

- `DominoGameController.cs` opens the table. `LocalDominoTable.cs` handles rooms, hand selection, board rendering and server updates.
- `DominoSession.cs` handles HTTP, WebSocket notifications and reconnection. `CutthroatMatch.cs` maps seats and evaluates playable tiles.
- `DominoArt.cs` provides tile faces and cached theme backs. Opponent racks use only public counts and theme IDs. `DominoMerchantShop.cs` and `DominoFinishers.cs` handle previews and purchases. `DominoImpact.cs` renders effects. `RubyStore.cs` connects to mobile stores.
- When present, `DominoAccount.cs` and `DominoHome.cs` extend the same table component with sign-in, recovery and daily claims.
