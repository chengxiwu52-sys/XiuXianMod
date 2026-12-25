using System;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// P4 神力「查看宗門」：點擊有王國的單位 → 顯示該王國宗門詳情；點擊空地／無王國單位 → 顯示全部宗門概覽。
    /// 這是 UI 入口輔助按鈕（非計劃書 §3.5 的數值型神力清單）。
    /// </summary>
    public static class ViewSectPower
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
                    power.id = Keys.PowerViewSect;
                    power.name = Keys.PowerViewSect;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerViewSect, XiuXianConfig.PowerViewSectIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[查看宗門] Register 例外：" + e);
                return false;
            }
        }

        private static bool OnPowerClicked(WorldTile pTile, string pPowerID)
        {
            try
            {
                Actor actor = PowerHelpers.FindActorOnTile(pTile);
                Kingdom kingdom = null;
                if (actor != null)
                {
                    try
                    {
                        if (actor.kingdom != null && !actor.kingdom.wild)
                        {
                            kingdom = actor.kingdom;
                        }
                    }
                    catch { kingdom = null; }
                }
                ModClass.LogInfo("[查看宗門] 點擊 " + (actor == null ? "（無單位）" : "actorId=" + actor.data.id) +
                    " 王國=" + (kingdom == null ? "（無）" : SectSystem.GetKingdomName(kingdom)) +
                    " 顯示=" + (kingdom != null ? "單一宗門" : "全部宗門概覽"));
                SectPanel.Show(kingdom);
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[查看宗門] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}