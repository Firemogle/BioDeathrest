# Deathrest Biosculptor Interface — RimWorld 1.7

The interface uses the vanilla Biosculpter nutrition hauling/storage system while keeping Deathrest as the sole controller of the biosculpting session.

## Current behavior
- Native `CompDeathrestBindable` remains responsible for Deathrest binding and capacity.
- The interface has no independent Start Biosculpting or Cancel Biosculpting button.
- The selected routine starts automatically when the natively bound pawn is in Deathrest and the biosculpter nutrition reservoir reaches 5 nutrition.
- The routine ends when its duration completes, or when the Deathrest session ends first; completion applies the selected effect.
- Default routine is Pleasure.
- The routine selector uses the selected routine's biosculpter icon.
- The building uses the vanilla `CompBiosculpterPod` storage/hauling component as a nutrition backend, while suppressing the native cycle controls and pawn-entry options.
- The building exposes `ITab_BiosculpterNutritionStorage` and vanilla-style nutrition storage settings, so normal haulers can load eligible food.
- Nutrition is liquified and consumed through the native biosculpter component.
- The `BiosculpterPod_Operating` effect remains active while a routine is running.

## Nutrient-pipe compatibility
When Vanilla Nutrient Paste Expanded is installed, the PipeSystem connector can draw from its nutrient-paste network and transfer the equivalent nutrition into the native biosculpter reservoir. The project must be built against the PipeSystem assembly shipped with the installed RimWorld 1.7-compatible VNPE version.

## Building
- Target framework: .NET 10 (`net10.0`), matching the RimWorld 1.7 Waylith runtime.
- Game references: `Assembly-CSharp.dll`, `UnityStubs.dll`, and `Waylith.dll` from the RimWorld 1.7 installation directory.
- PipeSystem reference: the RimWorld 1.7-compatible `PipeSystem.dll` from VNPE.
- The project defaults to the standard Steam Windows installation path. Override `RimWorldDir` or `PipeSystemAssemblyPath` in Visual Studio/MSBuild if your installation differs.

The project configuration is retargeted for 1.7. A successful compile against the actual 1.7 game and VNPE assemblies is still required before the build can be considered verified.
