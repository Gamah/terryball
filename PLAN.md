# PLAN.md

One flat table, ranked highest first. **A shipped row is deleted, not ticked**; when you close
one, put what a future session would get wrong without it into `CLAUDE.md` or `docs/`.

| # | Row |
|---|---|
| 80 | **Paint every panel; no Razor anywhere.** Convert the 19 `.razor` components under `Code/UI/` (their inline `<style>` blocks included) to `Panel`s laid out in C# and drawn with the engine's `Painter`, the way rotaliate-sbox did: read its `docs/painting.md` and `rotaliate/Code/UI/Paint/` and copy the shape (a `PaintPanel`/`PaintComponent` base, a `Look` of skins and shared shapes, containers owning the gaps), skinned from `WorldTheme`. Covers the screen-space HUD and every `WorldPanel` the builders spawn (`LaneBuilder`, `SpawnAreaBuilder`); `BallPreviewPanel` is a `ScenePanel` and can stay one inside a painted parent. When the last one goes, drop the `razor` target and `scripts/razorgen/` from `./check.sh`, the Razor usings and generated-source include from `Code/Terryball.Check.csproj`, and the Razor notes in `docs/checking.md` and `CLAUDE.md`; add a `docs/painting.md`. Each converted panel needs checking in the editor. |
