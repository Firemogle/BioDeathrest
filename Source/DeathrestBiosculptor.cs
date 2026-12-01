using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using PipeSystem;

namespace DeathrestBiosculptor
{
    public class DeathrestBiosculptorMod : Mod
    {
        public DeathrestBiosculptorMod(ModContentPack content) : base(content) { }
    }

    public class DeathrestBiosculptorEffectDef : Def
    {
        public string cycleKey;
        public string handlerClass;
        public int nutrition = 5;
        public int durationDays = 0;
        public bool requiresUltratechMedicine;

        public Type HandlerType
        {
            get
            {
                if (handlerClass.NullOrEmpty()) return null;
                return GenTypes.GetTypeInAnyAssembly(handlerClass);
            }
        }
    }

    public interface IDeathrestBiosculptorHandler
    {
        bool CanApply(Pawn pawn, string cycleKey, out string reason);
        void Apply(Pawn pawn, string cycleKey);
    }

    public abstract class VanillaHandlerBase : IDeathrestBiosculptorHandler
    {
        public virtual bool CanApply(Pawn pawn, string cycleKey, out string reason) { reason = null; return pawn != null && !pawn.Dead; }
        public abstract void Apply(Pawn pawn, string cycleKey);

        protected static void RemoveHediff(Pawn pawn, string defName)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            if (def == null) return;
            foreach (Hediff h in pawn.health.hediffSet.hediffs.Where(x => x.def == def).ToList())
                pawn.health.RemoveHediff(h);
        }
    }

    public class VanillaAgeReversalHandler : VanillaHandlerBase
    {
        public override bool CanApply(Pawn pawn, string cycleKey, out string reason)
        {
            if (!base.CanApply(pawn, cycleKey, out reason)) return false;
            if (pawn.ageTracker == null) { reason = "No age tracker."; return false; }
            if (pawn.ageTracker.AgeBiologicalYearsFloat <= 13f) { reason = "Pawn is already at the minimum age."; return false; }
            return true;
        }

        public override void Apply(Pawn pawn, string cycleKey)
        {
            const long yearTicks = 3600000L;
            long minimum = (long)(13f * yearTicks);
            pawn.ageTracker.AgeBiologicalTicks = Math.Max(minimum, pawn.ageTracker.AgeBiologicalTicks - yearTicks);
            ReflectionUtil.TryInvoke(pawn.ageTracker, "Notify_AgeReversal");
            AddTimedHediff(pawn, "DRB_AgeReversalReceived", 4);
        }

        private static void AddTimedHediff(Pawn pawn, string defName, int days)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            if (def == null) return;
            Hediff h = HediffMaker.MakeHediff(def, pawn);
            pawn.health.AddHediff(h);
            HediffComp_Disappears c = h.TryGetComp<HediffComp_Disappears>();
            if (c != null) c.ticksToDisappear = days * GenDate.TicksPerDay;
        }
    }

    public class VanillaMedicHandler : VanillaHandlerBase
    {
        private static readonly string[] Curable = { "Malaria", "SleepingSickness", "Flu", "Plague", "GutWorms", "MuscleParasites", "WoundInfection", "Scaria" };

        public override bool CanApply(Pawn pawn, string cycleKey, out string reason)
        {
            if (!base.CanApply(pawn, cycleKey, out reason)) return false;
            return true;
        }

        public override void Apply(Pawn pawn, string cycleKey)
        {
            ReflectionUtil.TryInvokeStatic(typeof(HealthUtility), "HealNonPermanentInjuriesAndRestoreLegs", pawn);
            RemoveHediff(pawn, "BloodLoss");
            Hediff disease = pawn.health.hediffSet.hediffs.FirstOrDefault(h => Curable.Contains(h.def.defName));
            if (disease != null) pawn.health.RemoveHediff(disease);
        }
    }

    public class VanillaBioregenerationHandler : VanillaHandlerBase
    {
        private static readonly HashSet<string> Restorable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Eye", "Ear", "Nose", "Finger", "Toe", "Tongue" };

        public override bool CanApply(Pawn pawn, string cycleKey, out string reason)
        {
            if (!base.CanApply(pawn, cycleKey, out reason)) return false;
            if (pawn.health?.hediffSet == null) { reason = "Pawn has no health tracker."; return false; }
            return true;
        }

        public override void Apply(Pawn pawn, string cycleKey)
        {
            ReflectionUtil.TryInvokeStatic(typeof(HealthUtility), "HealNonPermanentInjuriesAndRestoreLegs", pawn);

            List<Hediff> permanent = pawn.health.hediffSet.hediffs
                .Where(h => h is Hediff_Injury && h.IsPermanent())
                .ToList();
            if (permanent.Count > 0)
                pawn.health.RemoveHediff(permanent.RandomElement());

            foreach (Hediff_MissingPart missing in pawn.health.hediffSet.GetMissingPartsCommonAncestors().ToList())
            {
                if (missing.Part != null && Restorable.Contains(missing.Part.def.defName))
                    pawn.health.RestorePart(missing.Part);
            }
        }
    }

    public class VanillaPleasureHandler : VanillaHandlerBase
    {
        public override void Apply(Pawn pawn, string cycleKey)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("DRB_Pleasure");
            if (def == null) return;
            Hediff h = HediffMaker.MakeHediff(def, pawn);
            pawn.health.AddHediff(h);
            HediffComp_Disappears c = h.TryGetComp<HediffComp_Disappears>();
            if (c != null) c.ticksToDisappear = 12 * GenDate.TicksPerDay;
        }
    }

    public static class ReflectionUtil
    {
        public static object Get(object obj, string name)
        {
            if (obj == null) return null;
            Type t = obj.GetType();
            while (t != null)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null && p.GetMethod != null) { try { return p.GetValue(obj, null); } catch { } }
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) { try { return f.GetValue(obj); } catch { } }
                t = t.BaseType;
            }
            return null;
        }

        public static bool TryInvokeNumeric(object obj, string name, float value)
        {
            if (obj == null) return false;
            Type t = obj.GetType();
            while (t != null)
            {
                foreach (MethodInfo method in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (method.Name != name) continue;
                    ParameterInfo[] ps = method.GetParameters();
                    if (ps.Length != 1) continue;
                    try
                    {
                        Type pt = ps[0].ParameterType;
                        object arg;
                        if (pt == typeof(float)) arg = value;
                        else if (pt == typeof(double)) arg = (double)value;
                        else if (pt == typeof(int)) arg = Mathf.RoundToInt(value);
                        else continue;
                        method.Invoke(obj, new[] { arg });
                        return true;
                    }
                    catch { }
                }
                t = t.BaseType;
            }
            return false;
        }

        public static bool TrySet(object obj, string name, object value)
        {
            if (obj == null) return false;
            Type t = obj.GetType();
            while (t != null)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null && p.CanWrite) { try { p.SetValue(obj, value, null); return true; } catch { } }
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) { try { f.SetValue(obj, value); return true; } catch { } }
                t = t.BaseType;
            }
            return false;
        }

        public static bool TryInvoke(object obj, string methodName, params object[] args)
        {
            if (obj == null) return false;
            Type t = obj.GetType();
            while (t != null)
            {
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != methodName) continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length != args.Length) continue;
                    try { m.Invoke(obj, args); return true; } catch { }
                }
                t = t.BaseType;
            }
            return false;
        }

        public static bool TryInvokeStatic(Type type, string methodName, params object[] args)
        {
            if (type == null) return false;
            foreach (MethodInfo m in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (m.Name != methodName) continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != args.Length) continue;
                try
                {
                    m.Invoke(null, args);
                    return true;
                }
                catch { }
            }
            return false;
        }
    }

    public static class CycleCatalog
    {
        public class CycleInfo
        {
            public string key;
            public string label;
            public int durationDays;
            public int nutrition = 5;
            public string iconPath;
            public DeathrestBiosculptorEffectDef customDef;
        }

        private static IEnumerable<CompProperties> GetDefComps(ThingDef def)
        {
            if (def == null) yield break;
            FieldInfo field = typeof(ThingDef).GetField("comps", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null) yield break;
            object value = field.GetValue(def);
            if (value is System.Collections.IEnumerable enumerable)
            {
                foreach (object item in enumerable)
                {
                    if (item is CompProperties props) yield return props;
                }
            }
        }

        public static List<CycleInfo> GetCycles()
        {
            List<CycleInfo> result = new List<CycleInfo>();
            ThingDef pod = DefDatabase<ThingDef>.GetNamedSilentFail("BiosculpterPod");
            if (pod != null)
            {
                foreach (var comp in GetDefComps(pod))
                {
                    Type t = comp.GetType();
                    string n = t.Name;
                    if (!n.Contains("BiosculpterPod") || !n.Contains("Cycle")) continue;
                    string key = ReflectionUtil.Get(comp, "key") as string;
                    if (key.NullOrEmpty()) continue;
                    string label = ReflectionUtil.Get(comp, "label") as string;
                    int duration = Convert.ToInt32(ReflectionUtil.Get(comp, "durationDays") ?? 0);
                    string icon = ReflectionUtil.Get(comp, "iconPath") as string;
                    result.Add(new CycleInfo { key = key, label = label ?? key, durationDays = duration, iconPath = icon });
                }
            }

            foreach (DeathrestBiosculptorEffectDef def in DefDatabase<DeathrestBiosculptorEffectDef>.AllDefs)
            {
                CycleInfo existing = result.FirstOrDefault(x => x.key == def.cycleKey);
                if (existing != null) existing.customDef = def;
                else result.Add(new CycleInfo { key = def.cycleKey, label = def.label, durationDays = def.durationDays, nutrition = def.nutrition, customDef = def });
            }

            // Guaranteed vanilla fallbacks. This also protects the UI if a future
            // RimWorld build changes the internal ThingDef component representation.
            AddFallback(result, "medic", "Medic", 6, "UI/Gizmos/BiosculpterCycleHealing");
            AddFallback(result, "bioregeneration", "Bioregeneration", 25, "UI/Gizmos/BiosculpterCycleBioregeneration");
            AddFallback(result, "ageReversal", "Age reversal", 8, "UI/Gizmos/BiosculpterCycleAgeReversal");
            AddFallback(result, "pleasure", "Pleasure", 4, "UI/Gizmos/BiosculpterCyclePleasure");

            return result.GroupBy(x => x.key).Select(x => x.First()).OrderBy(x => x.label).ToList();
        }

        private static void AddFallback(List<CycleInfo> result, string key, string label, int days, string iconPath)
        {
            if (!result.Any(x => x.key == key))
                result.Add(new CycleInfo { key = key, label = label, durationDays = days, nutrition = 5, iconPath = iconPath });
        }
    }

    public class CompProperties_DeathrestBiosculptor : CompProperties
    {
        public int cyclePowerConsumption = 200;
        public int idlePowerConsumption = 25;
        public int nutritionRequired = 5;
        public int medicineRequired = 0;
        public CompProperties_DeathrestBiosculptor() { compClass = typeof(CompDeathrestBiosculptor); }
    }

    public class CompDeathrestBiosculptor : ThingComp
    {
        public string selectedCycle = "pleasure";
        public int ticksRemaining;
        public bool running;
        private int lastEffecterTick = -999999;
        private Effecter activeEffecter;

        private CompProperties_DeathrestBiosculptor Props => (CompProperties_DeathrestBiosculptor)props;

        public Pawn BoundPawn => DeathrestUtil.GetBoundPawn(parent);
        public bool IsDeathrestBound => BoundPawn != null;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref selectedCycle, "selectedCycle", "pleasure");
            Scribe_Values.Look(ref ticksRemaining, "ticksRemaining", 0);
            Scribe_Values.Look(ref running, "running", false);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (selectedCycle.NullOrEmpty()) selectedCycle = "pleasure";
            SyncNativeCycleSelection();
        }

        public override void CompTick()
        {
            base.CompTick();
            if (Find.TickManager.TicksGame % 60 != 0) return;

            // Native Deathrest binding is normally assigned by the vanilla deathrest
            // system.  Some 1.6 setups do not revisit already-built deathrest
            // facilities, however, so opportunistically perform the same native
            // BindTo operation when a valid deathrest pawn/casket is present.
            DeathrestUtil.TryAutoBindNative(parent);

            Pawn pawn = BoundPawn;
            bool deathresting = pawn != null && DeathrestUtil.IsInDeathrest(pawn);
            if (deathresting)
                TryPullPipeNutrition(Props.nutritionRequired - NativeNutritionLoaded);
            SyncNativeCycleSelection();
            LiquifyNativeNutrition();
            // No manual start/stop: the deathrest session controls the interface.
            if (!running && deathresting && NativeNutritionLoaded + 0.0001f >= Props.nutritionRequired)
                StartCycleAutomatically();

            if (!running) return;

            if (!deathresting)
            {
                // Deathrest ending ends the biosculpting session and completes
                // the selected routine at the same time.
                CompleteCycle();
                return;
            }

            if (!PowerOn()) return;
            DrawActiveEffect();
            if (--ticksRemaining <= 0) CompleteCycle();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            // Preserve vanilla Biosculpter nutrition controls (including manual
            // loading/ejection and the autoload toggle), but remove the vanilla
            // cycle-start controls because Deathrest owns the session lifecycle.
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                Command_Action action = g as Command_Action;
                if (action != null)
                {
                    string label = action.defaultLabel.NullOrEmpty() ? string.Empty : action.defaultLabel.ToLowerInvariant();
                    if ((label.Contains("start") && label.Contains("biosculpt")) ||
                        (label.Contains("select") && label.Contains("cycle")) ||
                        label == "biosculpt")
                        continue;
                }
                yield return g;
            }

            CycleCatalog.CycleInfo selected = CycleCatalog.GetCycles()
                .FirstOrDefault(x => x.key == selectedCycle)
                ?? CycleCatalog.GetCycles().FirstOrDefault(x => x.key == "pleasure");

            Texture2D icon = ContentFinder<Texture2D>.Get(
                selected?.iconPath ?? "UI/Gizmos/BiosculpterCyclePleasure", false);

            yield return new Command_Action
            {
                defaultLabel = "Biosculpting: " + (selected?.label ?? "Pleasure"),
                defaultDesc = "Select the biosculpting routine used automatically during Deathrest.",
                icon = icon,
                action = ChooseCycle
            };
        }

        public override string CompInspectStringExtra()
        {
            CycleCatalog.CycleInfo selected = CycleCatalog.GetCycles()
                .FirstOrDefault(x => x.key == selectedCycle);

            string status = "Routine: " + (selected?.label ?? "Pleasure");
            status += "\nNutrition: " + NativeNutritionLoaded.ToString("0.0") + " / " + Props.nutritionRequired.ToString("0.0");
            CompResource pipe = parent.TryGetComp<CompResource>();
            status += "\nNutrient pipe: " + (pipe != null && pipe.PipeNet != null ? "connected" : "not connected");
            if (running)
                status += "\nBiosculpting active: " + (ticksRemaining / (float)GenDate.TicksPerDay).ToString("0.0") + " days";
            return status;
        }

        private void SyncNativeCycleSelection()
        {
            CompBiosculpterPod native = parent.TryGetComp<CompBiosculpterPod>();
            if (native == null) return;
            // The vanilla nutrition/autoload code determines how much nutrition
            // is needed from the selected cycle key. Keep the native pod cycle
            // selection synchronized, but leave its timer at zero so the native
            // pod never starts a separate biosculpting session.
            ReflectionUtil.TrySet(native, "currentCycleKey", selectedCycle);
            ReflectionUtil.TrySet(native, "currentCycleTicksRemaining", 0);
        }

        private void ChooseCycle()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (CycleCatalog.CycleInfo cycle in CycleCatalog.GetCycles())
            {
                string key = cycle.key;
                options.Add(new FloatMenuOption(cycle.label, () => SelectCycle(key)));
            }
            if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
        }

        public void SelectCycle(string key)
        {
            if (!key.NullOrEmpty())
            {
                selectedCycle = key;
                SyncNativeCycleSelection();
            }
        }

        private void StartCycleAutomatically()
        {
            Pawn pawn = BoundPawn;
            if (pawn == null || !DeathrestUtil.IsInDeathrest(pawn) || running) return;

            CycleCatalog.CycleInfo cycle = CycleCatalog.GetCycles().FirstOrDefault(x => x.key == selectedCycle)
                ?? CycleCatalog.GetCycles().FirstOrDefault(x => x.key == "pleasure");
            if (cycle == null) return;

            IDeathrestBiosculptorHandler handler = ResolveHandler(cycle);
            string reason = null;
            if (handler == null || !handler.CanApply(pawn, cycle.key, out reason)) return;
            if (!TryConsumeNutrition(Props.nutritionRequired)) return;

            selectedCycle = cycle.key;
            ticksRemaining = Math.Max(1, cycle.durationDays) * GenDate.TicksPerDay;
            running = true;
            SetPowerDraw(true);
            if (parent.Spawned)
                parent.Map.mapDrawer.MapMeshDirty(parent.Position, MapMeshFlagDefOf.Things);
        }

        private void LiquifyNativeNutrition()
        {
            CompBiosculpterPod native = parent.TryGetComp<CompBiosculpterPod>();
            if (native == null) return;
            foreach (MethodInfo method in native.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (method.Name != "LiquifyNutrition") continue;
                if (method.GetParameters().Length != 0) continue;
                try { method.Invoke(native, null); } catch { }
                break;
            }
        }

        private float NativeNutritionLoaded
        {
            get
            {
                CompBiosculpterPod native = parent.TryGetComp<CompBiosculpterPod>();
                if (native == null) return 0f;

                // In RimWorld 1.6 the pod exposes NutritionLoaded.
                // RequiredNutritionRemaining belongs to the individual cycle
                // component, not the pod itself, so using it here always
                // reported zero nutrition on our interface.
                foreach (string name in new[] { "NutritionLoaded", "nutritionLoaded" })
                {
                    object value = ReflectionUtil.Get(native, name);
                    if (value is float f) return Mathf.Max(0f, f);
                    if (value is double d) return Mathf.Max(0f, (float)d);
                }

                // Fallback for small 1.6 revisions: the vanilla pod stores
                // liquified nutrition in a private field.
                foreach (string name in new[] { "liquifiedNutrition", "LiquifiedNutrition" })
                {
                    object value = ReflectionUtil.Get(native, name);
                    if (value is float f) return Mathf.Max(0f, f);
                    if (value is double d) return Mathf.Max(0f, (float)d);
                }
                return 0f;
            }
        }

        private void TryPullPipeNutrition(float amount)
        {
            if (amount <= 0.0001f) return;
            try
            {
                float drawn = OptionalPipeIntegration.TryPullNutrition(parent, amount);
                if (drawn > 0f)
                {
                    AddNativeNutrition(drawn);
                    LiquifyNativeNutrition();
                }
            }
            catch (Exception ex)
            {
                Log.Warning("Deathrest Biosculptor PipeSystem nutrition draw failed: " + ex.Message);
            }
        }

        private bool TryConsumeNutrition(float amount)
        {
            if (amount <= 0f) return true;

            // First use nutrition already loaded into the vanilla Biosculpter
            // component.  This is the same storage used by the normal
            // Biosculpter autoload/hauling system.
            LiquifyNativeNutrition();
            if (NativeNutritionLoaded >= amount - 0.0001f)
                return TryConsumeNativeNutrition(amount);

            // If the building is connected to VNPE's PipeSystem nutrient net,
            // draw directly from the network.  PipeSystem's PipeNet draws from
            // its storages and reports the amount actually removed.
            CompResource resource = parent.TryGetComp<CompResource>();
            if (resource != null && resource.PipeNet != null)
            {
                float drawn = 0f;
                resource.PipeNet.DrawAmongStorage(amount, out drawn, null, true);
                if (drawn > 0f)
                {
                    AddNativeNutrition(drawn);
                    LiquifyNativeNutrition();
                }
            }

            return NativeNutritionLoaded >= amount - 0.0001f && TryConsumeNativeNutrition(amount);
        }

        private bool TryConsumeNativeNutrition(float amount)
        {
            if (amount <= 0f) return true;
            CompBiosculpterPod native = parent.TryGetComp<CompBiosculpterPod>();
            if (native == null) return false;

            // CompBiosculpterPod keeps the usable nutrition as a private
            // liquifiedNutrition value in RimWorld 1.6.  Use the native
            // storage value rather than maintaining a second nutrition pool.
            foreach (string name in new[] { "liquifiedNutrition", "LiquifiedNutrition" })
            {
                object value = ReflectionUtil.Get(native, name);
                if (value is float f)
                {
                    if (f + 0.0001f < amount) return false;
                    ReflectionUtil.TrySet(native, name, Mathf.Max(0f, f - amount));
                    return true;
                }
                if (value is double d)
                {
                    if (d + 0.0001 < amount) return false;
                    ReflectionUtil.TrySet(native, name, Math.Max(0d, d - amount));
                    return true;
                }
            }
            return false;
        }

        private void AddNativeNutrition(float amount)
        {
            if (amount <= 0f) return;
            CompBiosculpterPod native = parent.TryGetComp<CompBiosculpterPod>();
            if (native == null) return;

            // Use the vanilla AddNutrition API when available.  Directly writing
            // liquifiedNutrition bypasses vanilla's contained/liquified nutrition
            // bookkeeping and is why the previous build could draw from the pipe
            // network without the pod actually becoming loadable.
            if (ReflectionUtil.TryInvokeNumeric(native, "AddNutrition", amount))
                return;

            // Fallback for a minor 1.6 API variation.
            foreach (string name in new[] { "liquifiedNutrition", "LiquifiedNutrition" })
            {
                object value = ReflectionUtil.Get(native, name);
                if (value is float f)
                {
                    ReflectionUtil.TrySet(native, name, f + amount);
                    return;
                }
                if (value is double d)
                {
                    ReflectionUtil.TrySet(native, name, d + amount);
                    return;
                }
            }
        }

        private void CompleteCycle()
        {
            if (!running) return;
            Pawn pawn = BoundPawn;
            CycleCatalog.CycleInfo cycle = CycleCatalog.GetCycles().FirstOrDefault(x => x.key == selectedCycle);

            running = false;
            ticksRemaining = 0;
            SetPowerDraw(false);
            activeEffecter?.Cleanup();
            activeEffecter = null;

            if (pawn != null && cycle != null)
            {
                IDeathrestBiosculptorHandler handler = ResolveHandler(cycle);
                try { handler?.Apply(pawn, cycle.key); }
                catch (Exception ex) { Log.Error("Deathrest Biosculptor failed to apply " + cycle.key + ": " + ex); }
                Messages.Message(pawn.LabelShort + " completed " + cycle.label + ".", MessageTypeDefOf.PositiveEvent, false);
            }
        }

        private IDeathrestBiosculptorHandler ResolveHandler(CycleCatalog.CycleInfo cycle)
        {
            Type t = cycle.customDef?.HandlerType;
            if (t == null)
            {
                switch (cycle.key)
                {
                    case "ageReversal": return new VanillaAgeReversalHandler();
                    case "medic": return new VanillaMedicHandler();
                    case "bioregeneration": return new VanillaBioregenerationHandler();
                    case "pleasure": return new VanillaPleasureHandler();
                    default: return null;
                }
            }
            if (!typeof(IDeathrestBiosculptorHandler).IsAssignableFrom(t)) return null;
            return (IDeathrestBiosculptorHandler)Activator.CreateInstance(t);
        }

        private bool PowerOn()
        {
            CompPowerTrader p = parent.TryGetComp<CompPowerTrader>();
            return p == null || p.PowerOn;
        }

        private void SetPowerDraw(bool active)
        {
            CompPowerTrader p = parent.TryGetComp<CompPowerTrader>();
            if (p == null) return;
            ReflectionUtil.TrySet(p, "PowerOutput", active ? -Props.cyclePowerConsumption : -Props.idlePowerConsumption);
            ReflectionUtil.TrySet(p, "powerOutput", active ? -Props.cyclePowerConsumption : -Props.idlePowerConsumption);
        }

        private void DrawActiveEffect()
        {
            if (Find.TickManager.TicksGame == lastEffecterTick || !parent.Spawned) return;
            lastEffecterTick = Find.TickManager.TicksGame;
            EffecterDef def = DefDatabase<EffecterDef>.GetNamedSilentFail("BiosculpterPod_Operating");
            if (def == null) return;
            if (activeEffecter == null) activeEffecter = def.Spawn(parent.Position, parent.Map);
            activeEffecter.EffectTick(parent, TargetInfo.Invalid);
        }
    }

    public static class DeathrestUtil
    {
        public static Pawn GetBoundPawn(Thing building)
        {
            if (building == null) return null;
            CompDeathrestBindable bindable = building.TryGetComp<CompDeathrestBindable>();
            if (bindable == null) return null;

            // RimWorld 1.6 exposes the bound pawn directly on the native
            // CompDeathrestBindable as BoundPawn. Prefer the native property;
            // reflection is retained as a compatibility fallback.
            try
            {
                PropertyInfo native = FindProperty(bindable.GetType(), "BoundPawn");
                if (native != null && native.GetMethod != null)
                {
                    object value = native.GetValue(bindable, null);
                    if (value is Pawn pawn) return pawn;
                }
            }
            catch { }

            Type t = bindable.GetType();
            while (t != null)
            {
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!typeof(Pawn).IsAssignableFrom(f.FieldType)) continue;
                    try { if (f.GetValue(bindable) is Pawn pawn) return pawn; } catch { }
                }
                foreach (PropertyInfo p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!typeof(Pawn).IsAssignableFrom(p.PropertyType) || p.GetIndexParameters().Length != 0 || p.GetMethod == null) continue;
                    try { if (p.GetValue(bindable, null) is Pawn pawn) return pawn; } catch { }
                }
                t = t.BaseType;
            }
            return null;
        }

        public static bool TryAutoBindNative(Thing building)
        {
            if (building == null || !building.Spawned) return false;
            CompDeathrestBindable bindable = building.TryGetComp<CompDeathrestBindable>();
            if (bindable == null || GetBoundPawn(building) != null) return false;

            Map map = building.Map;
            if (map == null) return false;
            ThingDef casketDef = DefDatabase<ThingDef>.GetNamedSilentFail("DeathrestCasket");
            if (casketDef == null) return false;

            foreach (Thing casket in map.listerThings.ThingsOfDef(casketDef))
            {
                Pawn pawn = GetCasketPawn(casket);
                if (pawn == null || !IsInDeathrest(pawn)) continue;

                MethodInfo canBind = FindMethod(bindable.GetType(), "CanBindTo");
                if (canBind != null)
                {
                    object can = InvokeBindMethod(canBind, bindable, pawn, casket);
                    if (can is bool b && !b) continue;
                }

                MethodInfo bind = FindMethod(bindable.GetType(), "BindTo");
                if (bind == null) continue;
                try
                {
                    InvokeBindMethod(bind, bindable, pawn, casket);
                    return GetBoundPawn(building) != null;
                }
                catch (Exception ex)
                {
                    Log.Warning("Deathrest Biosculptor native binding attempt failed: " + ex.Message);
                }
            }
            return false;
        }

        private static PropertyInfo FindProperty(Type type, string name)
        {
            while (type != null)
            {
                PropertyInfo p = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null) return p;
                type = type.BaseType;
            }
            return null;
        }

        private static MethodInfo FindMethod(Type type, string name)
        {
            while (type != null)
            {
                MethodInfo m = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(x => x.Name == name);
                if (m != null) return m;
                type = type.BaseType;
            }
            return null;
        }

        private static object InvokeBindMethod(MethodInfo method, object target, Pawn pawn, Thing casket)
        {
            ParameterInfo[] ps = method.GetParameters();
            object[] args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                Type pt = ps[i].ParameterType;
                if (pt.IsAssignableFrom(typeof(Pawn)) || typeof(Pawn).IsAssignableFrom(pt)) args[i] = pawn;
                else if (pt.IsAssignableFrom(typeof(Thing)) || typeof(Thing).IsAssignableFrom(pt)) args[i] = casket;
                else if (!pt.IsValueType) args[i] = null;
                else args[i] = Activator.CreateInstance(pt);
            }
            return method.Invoke(target, args);
        }

        private static Pawn GetCasketPawn(Thing casket)
        {
            if (casket == null) return null;

            // Query the known native casket assignment component. This avoids relying
            // on collection APIs that are not exposed by Thing in RimWorld 1.6.4850.
            ThingComp comp = casket.TryGetComp<CompAssignableToPawn_DeathrestCasket>();
            if (comp == null) return null;

            Type t = comp.GetType();
            while (t != null)
            {
                foreach (PropertyInfo p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!typeof(Pawn).IsAssignableFrom(p.PropertyType) || p.GetIndexParameters().Length != 0 || p.GetMethod == null) continue;
                    try { if (p.GetValue(comp, null) is Pawn pawn) return pawn; } catch { }
                }
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!typeof(Pawn).IsAssignableFrom(f.FieldType)) continue;
                    try { if (f.GetValue(comp) is Pawn pawn) return pawn; } catch { }
                }
                t = t.BaseType;
            }
            return null;
        }

        public static bool IsInDeathrest(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return false;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("Deathrest");
            return def != null && pawn.health.hediffSet.HasHediff(def);
        }
    }

    // This component subclasses the vanilla biosculpter component so the normal
    // Biosculpter hauling workgiver, float-menu loading, and nutrition storage UI
    // recognize the interface. Only the independent cycle-start controls are hidden.
    public class CompProperties_DeathrestBiosculptorNutrition : CompProperties_BiosculpterPod
    {
        public CompProperties_DeathrestBiosculptorNutrition()
        {
            compClass = typeof(CompDeathrestBiosculptorNutrition);
        }
    }

    public class CompDeathrestBiosculptorNutrition : CompBiosculpterPod
    {
        // Vanilla CompBiosculpterPod owns a real pod session and exposes an
        // EnterBiosculpterPod job. This component is used only as the nutrition
        // and hauling backend; CompDeathrestBiosculptor owns the Deathrest cycle.
        public override void CompTick()
        {
            // Intentionally do not call base.CompTick().
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.CompFloatMenuOptions(selPawn))
            {
                if (option == null) continue;
                string label = option.Label.NullOrEmpty() ? string.Empty : option.Label.ToLowerInvariant();
                if (label.Contains("get in") || label.Contains("enter biosculpter") || label.Contains("enter pod"))
                    continue;
                yield return option;
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            // The custom component supplies the only cycle selector.
            yield break;
        }
    }

}