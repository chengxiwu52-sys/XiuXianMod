using System;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// P2 神力「靈脈灌注」（定稿 §3.5）：點選世界上一格 → 以該格為中心半徑 3 注入靈氣；
    /// 受影響且有效靈氣達 80 的格自動標記為靈脈，並立刻寫回存檔。
    /// </summary>
    public static class QiInfusePower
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
                    power.id = Keys.PowerQiInfuse;
                    power.name = Keys.PowerQiInfuse;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerQiInfuse, XiuXianConfig.PowerQiInfuseIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[靈脈灌注] Register 例外：" + e);
                return false;
            }
        }

        private static bool OnPowerClicked(WorldTile pTile, string pPowerID)
        {
            try
            {
                if (pTile == null)
                {
                    ModClass.LogWarning("[靈脈灌注] 點擊格為空");
                    return false;
                }
                return QiMapSystem.InfuseArea(pTile, XiuXianConfig.QiInfuseRadius, XiuXianConfig.QiInfuseAmount);
            }
            catch (Exception e)
            {
                ModClass.LogError("[靈脈灌注] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}