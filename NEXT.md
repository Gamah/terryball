# NEXT

This file is a handoff for one session. Delete it once that session's branch is merged.

## Order

Read each row with `~/.claude/bin/plan-row <rank>`; never open `PLAN.md`.

1. **Wave 1, in parallel:** 78 (lanes side by side) and 77 (the crane that carries the ball).
   Their shared edge is the crane paths. 78 moves the landmarks and doesn't touch crane code;
   77 reads the landmarks and doesn't touch `LaneBuilder` geometry.
2. **Wave 2, in parallel, once 78 is merged into the consolidation branch:** 74 (masking units),
   73 (outdoor grounds), 72 (settees, consoles, signage). Each works in its own `LaneBuilder`
   partial files, which 78 creates.
3. **Wave 3:** 70 (the arrival lobby), after 72, since both reshape the concourse
   (`SpawnAreaBuilder`). Its row says it lands after "the Razor row": that row has already
   shipped, so ignore the clause.
4. Leave 65 (the host picks the lane count) unless asked.

## How

- Create one consolidation branch off `master` and push it. Every wave lands there, and it is
  the branch the user pulls and tests.
- One subagent per row, each in its own worktree on its own branch, started from the
  consolidation branch as it stands when that wave begins. Subagents never spawn subagents.
- Put the worktrees together in one folder (e.g. `../terryball-wt/<row>`), and symlink
  `sbox-public`, `sbox-docs`, `skafinity` and `rotaliate-sbox` into that folder. `check.sh` and
  the csproj resolve `../sbox-public` relative to the worktree.
- Brief each subagent with: the row text, `CLAUDE.md` and `~/.claude/sbox.md` to read first,
  engine sources at `/home/ai/sbox-public` and `/home/ai/sbox-docs/docs`, what its wave-mates
  are touching, and the instruction to commit on its own branch, never push or merge, and
  report `./check.sh` results and what needs checking in the editor.
- To consolidate: rebase each row branch onto the consolidation branch, resolve conflicts, run
  `./check.sh all` on the combined tree, then fast-forward. Delete the shipped rows from
  `PLAN.md`, push, and remove the worktrees and their branches.
- Tell the user what to check in the editor after each wave. Merge to `master` only on the word
  "merge".
