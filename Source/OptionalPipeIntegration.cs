using PipeSystem;
using RimWorld;
using Verse;

namespace DeathrestBiosculptor
{
    public static class OptionalPipeIntegration
    {
        // VNPE_NutrientPasteNet is a meal-based resource network. Its PipeNet
        // amount is measured in nutrient-paste meals, while Biosculpter nutrition
        // is measured in nutrition units. A nutrient-paste meal supplies the
        // Nutrition stat of MealNutrientPaste (normally 0.9).
        public static float TryPullNutrition(Thing parent, float nutritionAmount)
        {
            if (parent == null || nutritionAmount <= 0f) return 0f;

            CompResource resource = parent.TryGetComp<CompResource>();
            if (resource == null || resource.PipeNet == null) return 0f;

            float nutritionPerMeal = 0.9f;
            ThingDef paste = DefDatabase<ThingDef>.GetNamedSilentFail("MealNutrientPaste");
            if (paste != null)
            {
                try
                {
                    nutritionPerMeal = paste.GetStatValueAbstract(StatDefOf.Nutrition);
                    if (nutritionPerMeal <= 0f) nutritionPerMeal = 0.9f;
                }
                catch { nutritionPerMeal = 0.9f; }
            }

            float mealsWanted = nutritionAmount / nutritionPerMeal;
            float drawnMeals;
            resource.PipeNet.DrawAmongStorage(mealsWanted, out drawnMeals, null, true);
            if (drawnMeals <= 0f) return 0f;

            return drawnMeals * nutritionPerMeal;
        }
    }
}
