# Project structure

- `Assets/Scenes/DominoTableScene.unity` is the game scene.
- `Assets/Scripts/` holds the active table, networking, rendering, shop and related controllers. Confirm scene references before editing older components.
- `Assets/Resources/` contains runtime assets and billing settings. Preserve Unity asset GUIDs and associated metadata.
- `Packages/` and `ProjectSettings/` define dependencies and build settings. Keep generated Library, Temp, Logs and player output out of version control.
