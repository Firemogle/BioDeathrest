# Deathrest Biosculptor Interface — RimWorld 1.6.4850

This revision makes the interface use the vanilla Biosculpter nutrition hauling/storage system while keeping Deathrest as the sole controller of the biosculpting session.

## Changes in this revision
- Native `CompDeathrestBindable` remains responsible for Deathrest binding/capacity.
- The interface no longer has a Start Biosculpting or Cancel Biosculpting button.
- The selected routine starts automatically when the natively bound pawn is in Deathrest and the normal biosculpter nutrition reservoir reaches 5 nutrition.
- The routine ends when its normal biosculpter duration completes, or when the Deathrest session ends first; completion applies the selected effect.
- Default routine is Pleasure.
- The routine selector is a compact gizmo/drop-down and the selected routine's vanilla biosculpter icon is shown on the gizmo.
- The building now uses the vanilla `CompBiosculpterPod` storage/hauling component (subclassed only to suppress the native cycle gizmos).
- The building exposes `ITab_BiosculpterNutritionStorage` and vanilla-style nutrition storage settings, so normal haulers can automatically load eligible food.
- Nutrition is liquified and consumed through the native biosculpter component rather than the previous adjacent-food loader.
- The green `BiosculpterPod_Operating` effect remains active while the routine is running.

## Nutrient-pipe compatibility
This revision intentionally does not pretend to implement VNPE PipeSystem without the VNPE/VEF assemblies. The normal vanilla biosculpter autoload/storage path is implemented now. Native PipeSystem support can be added against the exact VNPE/VEF build once those assemblies are available.


## VNPE / PipeSystem integration
This revision references the supplied PipeSystem.dll and adds a `PipeSystem.CompProperties_Resource` connector using VNPE's `VNPE_NutrientPasteNet` when Vanilla Nutrient Paste Expanded is installed. During a Deathrest session, if the native Biosculpter nutrition storage is short, the interface withdraws the required amount from the connected nutrient-paste network and places it into the same native Biosculpter nutrition reservoir before starting the cycle. The existing vanilla Biosculpter food autoload/storage behavior remains enabled.
