# RimWorld 1.6.4850 API audit

This source tree was audited against the supplied `References/Assembly-CSharp.dll` for the API errors encountered during this project.

## Corrected

- Removed every `Thing.AllComps` use.
- Removed every `Thing.GetComp<T>()` use. Component access uses `TryGetComp<T>()`.
- `CompAssignableToPawn_DeathrestCasket`, `CompDeathrestBindable`, `CompBiosculpterPod`, and `CompPowerTrader` are present in the supplied Assembly-CSharp.dll.
- The supplied Assembly-CSharp.dll contains `CompDeathrestBindable.BoundPawn` and `CompBiosculpterPod.AddNutrition`.
- Native Biosculpter component classes used by the XML are present in the supplied Assembly-CSharp.dll.

## Intentional reflection

Reflection is retained for native members whose exact visibility/signature should not be hard-coded into the mod:

- `CompDeathrestBindable.BoundPawn`
- `CompDeathrestBindable.CanBindTo` / `BindTo`
- `CompBiosculpterPod.AddNutrition`
- native nutrition storage fields/properties
- power output members

This keeps the project source compatible with the supplied 1.6.4850 assembly while avoiding another compile-time API mismatch.

## Build note

The supplied references are the authoritative RimWorld 1.6.4850 files for this project. The development container does not include Visual Studio/MSBuild, so final C# compilation still needs to be performed by the user's Visual Studio 2022 environment.
