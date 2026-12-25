using System;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Content.Powers
{
    /// <summary>P1a 神力「查看修士」：點選角色 → 打開修士面板（靈根／境界／修為／修煉速度／所在格靈氣）。</summary>
    public static class InspectCultivatorPower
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
                    power.id = Keys.PowerInspect;
                    power.name = Keys.PowerInspect; // 本地化 key：xxm_power_inspect / _description
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerInspect, XiuXianConfig.PowerInspectIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[查看修士] Register 例外：" + e);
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
                    ModClass.LogInfo("[查看修士] 點擊格 " + where + " 沒有存活單位");
                    return false;
                }
                CultivatorPanel.Show(actor);
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[查看修士] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}