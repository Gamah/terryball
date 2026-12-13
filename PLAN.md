# PLAN.md

One flat table, ranked highest first. **A shipped row is deleted, not ticked**; when you close
one, put what a future session would get wrong without it into `CLAUDE.md` or `docs/`.

| # | Row |
|---|---|
| 90 | **Compile skafinity with the game.** s&box dropped the library system (Iteration 17, sbox-public `bba2d7470`), so `Libraries/gamah.skafinity` is no longer compiled and every `Skafinity.*` use fails CS0246, on the Steam build too. Delete `Libraries/gamah.skafinity` (its `.bin/` and `ProjectSettings/` are tracked editor output) and vendor skafinity's master the way rotaliate-sbox `skafinity-in-game` does: skafinity's `sbox/Code/Skafinity/` to `Code/Skafinity/`, `sbox/Assets/skafinity.config.json` to `Assets/`, pinned in `scripts/skafinity/UPSTREAM`. Copy its `Editor/SkafinitySync.cs` (re-syncs on editor open from `../skafinity`'s origin/master or GitHub) and `scripts/skafinity/sync.sh`; here the project root is the repo root, not a `rotaliate/` subfolder, so the game and sibling paths change. Current master has no `.razor`, so this copy's `SkafinityMusicPanel.razor` and `.razor.scss` go. Update `CLAUDE.md` (contracts and Stack rows) and `docs/audio.md`. |
