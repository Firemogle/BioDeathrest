# Deathrest Biosculptor — RimWorld 1.7 build notes

Target: RimWorld 1.7 / .NET 10 (`net10.0`).

## 1.7 project retarget
- The project uses the same .NET 10 / Waylith reference layout as the GeneticMod 1.7 project.
- Game references resolve from the RimWorld installation root: `Assembly-CSharp.dll`, `UnityStubs.dll`, and `Waylith.dll`.
- The PipeSystem reference is configurable through `PipeSystemAssemblyPath` and must point to the assembly supplied by the installed RimWorld 1.7-compatible Vanilla Nutrient Paste Expanded version.
- The default game path is the standard Steam Windows installation. Override `RimWorldDir` or `PipeSystemAssemblyPath` when needed.
- The build includes validation errors when required 1.7 references are missing; it does not fall back to the repository's old 1.6 reference copies.

## Existing interface behavior to preserve
- Native Deathrest binding and capacity remain authoritative.
- Vanilla Biosculpter nutrition hauling/storage remains the nutrition backend.
- Five nutrition is required to start a routine.
- Deathrest controls the session lifecycle; the pawn is not sent through a separate vanilla biosculpter entry session.
- Existing Medic, Bioregeneration, Age Reversal, and Pleasure handlers remain in place.
- Optional VNPE nutrient-paste pipe integration remains available.

## Verification status
The project metadata and reference resolution have been retargeted to the RimWorld 1.7 .NET 10 runtime. The checked-in Assembly-CSharp reference and prior API audit are from RimWorld 1.6.4850; they are historical only and are not evidence of 1.7 API compatibility. A build against the user's actual RimWorld 1.7 and VNPE assemblies is still required. Any compile errors from that build must be corrected before release.
