# Frontend agent guidance

## Working in this repository

- Start with `.agents/project-index.md` and search the relevant folder map under `.agents/code-map/` for the symbol or route. Check current source before editing. Update affected map entries when symbols move or change.
- Read the relevant sections of `.agents/rules/project-guidelines.md` and `.agents/rules/project-structure.md`. Paths in this guide are relative to the repository root.
- Keep plans short and searches focused. Reuse existing findings and avoid unrelated scans, refactors, dependency changes and formatting churn.
- Do not run or validate your own tasks directly; delegate execution and verification to another agent (subagent/worker). Give each task a generous retry budget: allow up to 5 attempts on the initial approach, and if it keeps failing, pivot to a different out-of-the-box idea (up to 8 total attempts across distinct approaches) before returning to the user with what was tried and why it remains blocked.
- Trace the affected workflow from the triggering action through callbacks, API contracts, persistence and error handling. Check the other repository when changing a shared field or endpoint.
- Give each module one clear responsibility. Preserve public interfaces and follow the existing directory layout. Ask before destructive database or infrastructure changes.
- Run targeted checks and `git diff --check`. Report changed files, checks, results and any limitations. Distinguish existing failures from new ones.
- Keep the agent entry files in sync when changing shared instructions. They are AGENTS.md, CLAUDE.md, GEMINI.md, antigravity.md and .github/copilot-instructions.md.

## Domino frontend

Use Unity 6.6.7 with the existing Canvas, uGUI and TextMeshPro controls. Open `Assets/Scenes/DominoTableScene.unity`. Confirm the configured API endpoint before entering Play mode. Check the matching Domino backend route when changing a payload.

Keep the board legible across aspect ratios. Preserve the choice of either end when both are legal, including matching ends. Use the player's own seat for the hand and keep other hands private.

Any finisher that shows skin, hands, or a winning character must use the winner's custom character skin (`DominoCharacter.Skin(WinnerLook)`) and custom `DominoCharacter` avatar rather than a random or hardcoded skin tone when a custom character is saved.

## Deployment

Keep the five entry files and `.agents/` tracked on main. For a source bundle, run `git archive --format=zip --output=../Domino_Front-deploy.zip HEAD`. Deploy the resulting archive or a verified build artifact. A full Git checkout contains the agent files. Keep the deployment exclusions synchronized when adding an entry point.
