# PLAN.md

One flat table, ranked highest first. **A shipped row is deleted, not ticked**; when you close
one, put what a future session would get wrong without it into `CLAUDE.md` or `docs/`.

| # | Row |
|---|---|
| 90 | **Compile skafinity with the game.** s&box dropped the library system (Iteration 17, sbox-public `bba2d7470`), so `Libraries/gamah.skafinity` is no longer compiled or referenced and every `Skafinity.*` use fails CS0246, on the Steam build too. Move its `Code/` to `Code/Skafinity/` and `skafinity.config.json` to `Assets/` (where `FileSystem.Mounted` still finds it), drop the `.sbproj` and `.version`, and remove the tracked `.bin/` and `ProjectSettings/` inside it, which are editor output. Update `CLAUDE.md` (contracts and Stack rows) and `docs/audio.md`. This copy (1.0.341414) still carries `SkafinityMusicPanel.razor` and its `.razor.scss`; inside the game the stylesheet ships from the game's own package. rotaliate-sbox `d806086` did the same move; skafinity's README Install section describes it. Re-syncing to current skafinity is a separate choice. |
