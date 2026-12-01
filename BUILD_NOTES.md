# Deathrest Biosculptor — RimWorld 1.7 build notes

Target: RimWorld 1.7 / .NET Framework 4.7.2.

## 1.7 project retarget
- The project now resolves `Assembly-CSharp.dll` and `UnityEngine.CoreModule.dll` from the RimWorld 1.7 managed directory rather than the repository's old 1.6 reference copies.
- The PipeSystem reference is configurable through `PipeSystemAssemblyPath` and must point to the assembly supplied by the installed RimWorld 1.7-compatible Vanilla Nutrient Paste Expanded version.
- The default game path is the standard Steam Windows installation. Override `RimWorldDir` or `RimWorldManagedDir` when needed.
- The build includes validation errors when required 1.7 references are missing; it will not silently fall back to the old 1.6 Assembly-CSharp reference.

## Existing interface behavior to preserve
- Native Deathrest binding and capacity remain authoritative.
- Vanilla Biosculpter nutrition hauling/storage remains the nutrition backend.
- Five nutrition is required to start a routine.
- Deathrest controls the session lifecycle; the pawn is not sent through a separate vanilla biosculpter entry session.
- Existing Medic, Bioregeneration, Age Reversal, and Pleasure handlers remain in place.
- Optional VNPE nutrient-paste pipe integration remains available.

## Verification status
The project metadata and reference resolution have been retargeted to RimWorld 1.7. This repository's checked-in Assembly-CSharp reference and prior API audit are from RimWorld 1.6.4850; they are historical only and are not evidence of 1.7 API compatibility. A build against the user's actual RimWorld 1.7 and VNPE assemblies is still required. Any compile errors from that build must be corrected before release.
