using System;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>P3 神力「賜丹」（定稿 §3.5）：點選一名修士 → 直接提升修為並增加下次突破成功率（丹藥不做成物品）。</summary>
    public static class GrantPillPower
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
                    power.id = Keys.PowerGrantPill;
                    power.name = Keys.PowerGrantPill;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerGrantPill,
                    XiuXianConfig.PowerGrantPillIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[賜丹] Register 例外：" + e);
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
                    ModClass.LogInfo("[賜丹] 點擊格沒有存活單位");
                    return false;
                }
                if (!actor.isSapient())
                {
                    ModClass.LogInfo("[賜丹] 目標非智慧生物，拒絕 actorId=" + actor.data.id);
                    return false;
                }
                CultivatorData data = SideTableSystem.GetOrCreate(actor);
                if (data == null)
                {
                    ModClass.LogWarning("[賜丹] 取不到側表資料 actorId=" + actor.data.id);
                    return false;
                }
                bool ok = AlchemySystem.GrantPill(actor, data);
                if (ok)
                {
                    SideTableSystem.Flush("power-pill");
                    CultivatorPanel.Show(actor);
                }
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[賜丹] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}