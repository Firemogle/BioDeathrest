# Deathrest Biosculptor - PipeSystem / Native Loading Revision

Target: RimWorld 1.6.4850

Changes in this revision:
- Removed the explicit CompDeathrestBindable stackLimit so native Deathrest Capacity is the limiting factor for multiple interfaces.
- Added the real vanilla Biosculpter cycle component definitions (Medic, Bioregeneration, Age Reversal, Pleasure) so CompBiosculpterPod has native cycle metadata and nutrition requirements.
- Synchronizes the selected routine to CompBiosculpterPod.currentCycleKey so vanilla nutrition/autoload code knows that 5 nutrition is required.
- Preserves vanilla Biosculpter nutrition gizmos for manual loading/ejection/autoload, while filtering the vanilla cycle-start controls.
- Keeps Deathrest as the only operation lifecycle; the custom component starts/completes the selected routine with Deathrest.
- PipeSystem nutrition now attempts DrawResource first and DrawAmongStorage as a compatibility fallback.
- Pipe nutrition is pulled while the bound pawn is actively deathresting and below the 5-nutrition reservoir.

Build notes:
- This package is source/Studio-ready and includes Assembly-CSharp, Unity GUI modules, PipeSystem and VEF references.
- The assistant environment does not have the user's Visual Studio/MSBuild installation, so compilation should be performed in Visual Studio 2022 on the user's machine.

## Deathrest-only session / nutrition backend revision
- `CompDeathrestBiosculptorNutrition` no longer runs `CompBiosculpterPod.CompTick`, preventing the vanilla pod session state machine from making the deathrest pawn enter the interface.
- Its native float-menu options are retained except for Enter/Get-In options, preserving nutrition loading.
- Reflection helpers now walk the complete inheritance chain, so private fields and methods declared by `CompBiosculpterPod` are reachable from the derived nutrition component.
- VNPE nutrient-paste pipe amounts are converted from meal units to nutrition using `MealNutrientPaste`'s `Nutrition` stat before feeding the native Biosculpter nutrition store.
