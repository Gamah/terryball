# Checking without the editor

The s&box editor owns the build. The game needs a real GPU: this host has only llvmpipe, which
renders blank or garbled frames, so running the game happens on a machine with one. Everything else
can be checked here, and `./check.sh` is the whole of it.

| `./check.sh …` | what it does |
| --- | --- |
| `test` | `dotnet test` over the engine-free game logic (`Tests/`) |
| `check` | compiles the whole game assembly against the engine's own assemblies |
| `editor` | compiles the editor assembly (`Editor/`) against that and the engine's tool assemblies |
| `whitelist` | the API whitelist, from the engine's own access walker over what `check` compiled |
| `engine` | builds those assemblies from a public `sbox-public` checkout |
| `razor` | the Razor transpile `check` depends on |
| `skafinity` | re-vendors skafinity from its master; `--check` only reports whether it is behind (`docs/audio.md`) |
| `all` | `test`, `check`, `editor`, `whitelist` |

## The tests

`Tests/` compiles engine-free files from `Code/` directly — `Code/Game/Scoring.cs` (frame scoring, the
10th-frame rules, the roster's wire encoding) — so a rule is moved behind a plain signature before it
can be tested. A file with a `Sandbox` type in it cannot join them.

## Where the engine assemblies come from

`sbox-public` is a public source distribution: its native half comes down as prebuilt artifacts, so
the managed half builds off Windows. `./check.sh engine` runs that build in the checkout `$SBOX_SRC`
names (`../sbox-public` by default) and it lands in `game/bin/managed`, which `$SBOX_MANAGED` points
at. It is only needed again when that checkout moves. The engine targets .NET 11, so the checks run
on the `dotnet11` toolchain.

**Check which remote that checkout is on before concluding an API does not exist.** A clone may carry
a fork as `origin` and Facepunch as `upstream`; grepping the worktree then answers for whichever
snapshot the fork stopped at. The assemblies the type check compiles against are equally a snapshot:
anything added upstream since the last `./check.sh engine` is a compile error here and not in the
editor.

**Its source tree is a filtered export** (`engine/Tools/SboxBuild/Steps/SyncPublicRepoFilter.py`), so
an API missing from it may still exist in the shipped engine. For "does this API exist", read the
**built assemblies** in `game/bin/managed`; the source tree proves only what it contains.

Shader compilation is an editor-side job.

## What the check is

`Code/Terryball.Check.csproj` is the editor's generated project written out by hand: the same
references, analyzers, global usings, language level and `SANDBOX` define that `sbox-public`'s
`engine/Sandbox.SolutionGenerator` emits. So the engine's own analyzers run — the host-migration
warnings are theirs — and a type error here is a type error in the editor. It is not the editor's
project: the editor writes and owns `terryball.csproj` beside it.

Razor comes in pre-transpiled. s&box vendors a patched `Microsoft.AspNetCore.Razor.Language` inside
`Sandbox.Razor.dll` whose dialect is laxer than the Razor SDK's, so `scripts/razorgen/` generates the
C# with the engine's own Razor and the check compiles that. Everything under `build/` is its output.

**Every `.razor` declares `@namespace Terryball`.** Without one the engine namespaces a component by
its folder under the project's root namespace (`Sandbox`), so `Code/UI/X.razor` would land in
`Sandbox.UI`, the engine's own UI namespace. razorgen refuses a file without one.

**A stylesheet is invisible to every check here.** razorgen transpiles markup and never reads a
`<style>` block or a `.scss`, so a broken one compiles clean and fails in the editor.

## The whitelist

The editor enforces the API whitelist while compiling: `Sandbox.Compiling`'s `AccessWalker` walks each
syntax tree with its semantic model and reports `SB500` for a prohibited API or base class.
`check` writes the sources and references it compiled to `build/check/obj/whitelist.*`, and
`scripts/whitelist/` builds a Roslyn compilation from them and runs that same walker over it, loaded
out of `game/bin/managed` by reflection since the type is internal. The rules are the engine's, not a
re-reading of them.

## What it cannot tell you

It type-checks; it does not run.

The engine's code generator is half-silent here for the same reason. `Sandbox.Generator` runs as a
Roslyn source generator through the `<Analyzer>` reference, but its rewriting passes are gated on
`IsFullGeneration`, true only when the engine drives the generator itself, as it does in the editor.
So the passes that *add* code are not exercised, and what they emit can fail to compile there while
this is green. The rule that bites: `DefaultValue.VisitProperty` copies an auto-property's
initializer expression into a `[DefaultValue(...)]` attribute whenever the property is an int, bool,
float, string or enum, so **such an initializer has to be a constant expression**. Scene wiring,
component property values, panel layout, networking and anything about how the game looks or feels
are only ever answered by running it.
