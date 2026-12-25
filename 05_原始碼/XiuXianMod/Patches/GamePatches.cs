using System.Reflection;
using HarmonyLib;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Systems;

namespace XiuXianMod.Patches
{
    /// <summary>
    /// P1a 正式 Harmony 補丁（取代已刪除的 SpikePatches）：
    ///   - Actor.die(bool, AttackType, bool, bool) Postfix → 修士死亡即時刪除側表該筆（1a-3）
    ///   - MapBox.clearWorld Postfix → 世界被清空時清記憶體側表與關閉修士面板
    ///   - MapBox.startTheGame Postfix → 讀檔完成／新世界產生完成時嘗試重新對齊世界並還原側表
    ///     （2026-12-24 實測：此鉤子在 NML 1.2.1 下未被呼叫；實際還原靠 SideTableSystem.EnsureWorld()
    ///      的惰性對齊，補丁保留待 B-26 查明真正會被呼叫的載入完成方法）
    ///   - MapStats.updateWorldTime Postfix（P1b）→ 非暫停時的模擬時間推進點，驅動每日修為累積／突破／效能取樣
    ///   - BabyMaker.makeBaby Postfix（P1b）→ 新生兒抽靈根（掛 trait＋建側表）
    ///   - ActorManager.createNewUnit Postfix（P1b）→ 自然生成／神力召喚的新單位抽靈根
    ///     （2026-12-24 實測：新世界動物增長走 WorldBehaviourActions.updateUnitSpawn → spawnNewUnit → createNewUnit，
    ///      不走 makeBaby，只補 makeBaby 會導致出生靈根覆蓋率為 0）
    /// 所有補丁本體都包 try/catch，例外只記 log，不影響遊戲。
    /// </summary>
    public static class GamePatches
    {
        public const string HarmonyId = "cheng.xiuxianmod";
        private static bool _applied;

        public static bool Apply()
        {
            if (_applied)
            {
                return true;
            }
            try
            {
                Harmony harmony = new Harmony(HarmonyId);
                harmony.PatchAll(Assembly.GetExecutingAssembly());
                var patched = new System.Collections.Generic.List<string>();
                foreach (MethodBase mb in harmony.GetPatchedMethods())
                {
                    patched.Add(mb.DeclaringType.Name + "." + mb.Name);
                }
                _applied = true;
                ModClass.LogInfo("[patch] Harmony patches 已套用（Actor.die / Actor.getHit[P4陣宗減傷] / MapBox.clearWorld / MapBox.startTheGame / MapStats.updateWorldTime / BabyMaker.makeBaby / ActorManager.createNewUnit），HarmonyId=" + HarmonyId +
                    "｜實際已補丁 " + patched.Count + " 個：" + string.Join("、", patched));
                return true;
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] Harmony patch 套用失敗：" + e);
                return false;
            }
        }
    }

    /// <summary>P4 陣宗減傷：Actor.getHit 是所有傷害入口，陣宗成員所受傷害 -15%。失敗只記 log。</summary>
    [HarmonyPatch(typeof(Actor), nameof(Actor.getHit))]
    internal static class ActorGetHitFormationPatch
    {
        private static void Prefix(Actor __instance, ref float pDamage)
        {
            if (XiuXianConfig.DevPerfBaselineMode || CultivationSystem.DebugBypassModLogic) return;
            try
            {
                if (pDamage <= 0f || __instance == null || __instance.data == null) return;
                if (SectSystem.GetPathForActor(__instance) != SectSystem.PathFormation) return;
                float mult = (float)(1.0 - XiuXianConfig.SectFormationDamageReduction);
                if (mult < 0f) mult = 0f;
                float reduced = pDamage * mult;
                if (pDamage >= 1f && reduced < 1f) reduced = 1f;
                pDamage = reduced;
            }
            catch (System.Exception e)
            {
                ModClass.LogWarning("[patch] Actor.getHit 陣宗減傷 prefix 例外：" + e.Message);
            }
        }
    }

    /// <summary>死亡清理：Actor.die 是原版所有死亡路徑的共同出口（checkDeath / dieAndDestroy / dieSimpleNone…）。</summary>
    [HarmonyPatch(typeof(Actor), nameof(Actor.die))]
    internal static class ActorDiePatch
    {
        private static void Postfix(Actor __instance)
        {
            if (XiuXianConfig.DevPerfBaselineMode || CultivationSystem.DebugBypassModLogic) return;
            try
            {
                SideTableSystem.OnActorDied(__instance);
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] Actor.die postfix 例外：" + e);
            }
        }
    }

    /// <summary>世界被清空（開新世界／切世界前）：先把記憶體側表清掉，避免舊世界資料殘留。</summary>
    [HarmonyPatch(typeof(MapBox), nameof(MapBox.clearWorld))]
    internal static class MapBoxClearWorldPatch
    {
        private static void Postfix()
        {
            if (XiuXianConfig.DevPerfBaselineMode || CultivationSystem.DebugBypassModLogic) return;
            try
            {
                SideTableSystem.OnWorldCleared("MapBox.clearWorld");
                CultivatorPanel.Hide("MapBox.clearWorld");
                SectPanel.Hide("MapBox.clearWorld");
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] MapBox.clearWorld postfix 例外：" + e);
            }
        }
    }

    /// <summary>P1b：世界時間推進點（暫停時原版不會呼叫 updateWorldTime）。驅動每日修煉累積與效能取樣。</summary>
    [HarmonyPatch(typeof(MapStats), nameof(MapStats.updateWorldTime))]
    internal static class MapStatsUpdateWorldTimePatch
    {
        private static void Postfix(MapStats __instance, float pElapsed)
        {
            try
            {
                CultivationSystem.OnWorldTimeUpdated(__instance, pElapsed);
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] MapStats.updateWorldTime postfix 例外：" + e);
            }
            try
            {
                DevTestHarness.OnWorldTick();
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] DevTestHarness 例外：" + e);
            }
        }
    }

    /// <summary>P1b：新生兒出生 → 依 RootTable 機率抽靈根（30% 有靈根），掛 trait＋建側表。</summary>
    [HarmonyPatch(typeof(BabyMaker), nameof(BabyMaker.makeBaby))]
    internal static class BabyMakerMakeBabyPatch
    {
        private static void Postfix(Actor __result)
        {
            if (XiuXianConfig.DevPerfBaselineMode || CultivationSystem.DebugBypassModLogic) return;
            try
            {
                RootLifecycleSystem.OnBabyBorn(__result);
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] BabyMaker.makeBaby postfix 例外：" + e);
            }
        }
    }

    /// <summary>P1b：自然生成／神力召喚的新單位（ActorManager.createNewUnit 是所有 spawnNewUnit 的共同出口）。
    /// 讀檔還原走 ActorManager.loadObject，不會經過這裡，因此不會重抽既有存檔單位的靈根。</summary>
    [HarmonyPatch(typeof(ActorManager), nameof(ActorManager.createNewUnit))]
    internal static class ActorManagerCreateNewUnitPatch
    {
        private static void Postfix(Actor __result)
        {
            if (XiuXianConfig.DevPerfBaselineMode || CultivationSystem.DebugBypassModLogic) return;
            try
            {
                RootLifecycleSystem.OnUnitSpawned(__result);
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] ActorManager.createNewUnit postfix 例外：" + e);
            }
        }
    }

    /// <summary>世界就緒（讀檔完成或新世界產生完成）：嘗試重新對齊存檔識別鍵、還原側表、清髒資料。</summary>
    [HarmonyPatch(typeof(MapBox), nameof(MapBox.startTheGame))]
    internal static class MapBoxStartTheGamePatch
    {
        private static void Postfix()
        {
            if (XiuXianConfig.DevPerfBaselineMode || CultivationSystem.DebugBypassModLogic) return;
            try
            {
                SideTableSystem.OnWorldReady("MapBox.startTheGame");
            }
            catch (System.Exception e)
            {
                ModClass.LogError("[patch] MapBox.startTheGame postfix 例外：" + e);
            }
        }
    }
}