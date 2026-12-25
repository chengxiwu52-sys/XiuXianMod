using System;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// P4 神力「仙緣」（計劃書 §3.5）：點選角色 → 賜予一次必定突破成功（含天劫階段成功判定）；
    /// 若角色尚未累積到當前境界門檻，直接補足修為到門檻 +1，下一遊戲日修煉結算即自動觸發突破。
    /// 仙緣標記保存在側表 guaranteedBreakthrough，由 BreakthroughSystem 消耗。
    /// </summary>
    public static class GrantDestinyPower
    {
        private static bool _powerAdded;
        private static bool _registered;

        public static bool Register()
        {
            if (_registered)
            {
                return true;
            }
            try
            {
                if (!_powerAdded)
                {
                    GodPower power = new GodPower();
                    power.id = Keys.PowerGrantDestiny;
                    power.name = Keys.PowerGrantDestiny;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerGrantDestiny, XiuXianConfig.PowerGrantDestinyIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[仙緣] Register 例外：" + e);
                return false;
            }
        }

        private static bool OnPowerClicked(WorldTile pTile, string pPowerID)
        {
            try
            {
                Actor actor = PowerHelpers.FindActorOnTile(pTile);
                if (actor == null)
                {
                    string where = pTile == null ? "（無格資料）" : "(" + pTile.x + "," + pTile.y + ")";
                    ModClass.LogInfo("[仙緣] 點擊格 " + where + " 沒有存活單位");
                    return false;
                }
                if (!actor.isSapient())
                {
                    ModClass.LogInfo("[仙緣] 目標非智慧生物，拒絕 actorId=" + actor.data.id + " name=" + SafeName(actor));
                    return false;
                }
                CultivatorData data = SideTableSystem.GetOrCreate(actor);
                if (data == null)
                {
                    ModClass.LogWarning("[仙緣] 取不到側表資料（世界未就緒？），略過 actorId=" + actor.data.id);
                    return false;
                }
                if (data.ascended)
                {
                    ModClass.LogInfo("[仙緣] actorId=" + actor.data.id + " name=" + SafeName(actor) + " 已飛升，仙緣無效");
                    return false;
                }
                data.guaranteedBreakthrough = true;
                RealmDef realm = data.realmRef ?? RealmTable.Get(RealmTable.MortalIndex);
                double before = data.cultivation;
                bool toppedUp = false;
                if (realm != null && data.cultivation < realm.RequiredCultivation)
                {
                    double need = realm.RequiredCultivation - data.cultivation;
                    SideTableSystem.AddCultivationDeferred(data, need + 1.0);
                    toppedUp = true;
                }
                try { SideTableSystem.Flush("grant-destiny"); } catch { }
                ModClass.LogInfo("[仙緣] actorId=" + actor.data.id + " name=" + SafeName(actor) +
                    " 境界=" + (realm != null ? realm.Id : "?") + " 修為 " + before.ToString("0.0") + " → " +
                    data.cultivation.ToString("0.0") + " 補足門檻=" + toppedUp +
                    " 仙緣=待用（下次突破必定成功，含天劫階段）｜" + SideTableSystem.DebugSummary());

                CultivatorPanel.Show(actor);
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[仙緣] OnPowerClicked 例外：" + e);
                return false;
            }
        }

        private static string SafeName(Actor pActor)
        {
            try { return pActor != null ? (pActor.getName() ?? "?") : "?"; }
            catch { return "?"; }
        }
    }
}