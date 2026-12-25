using System;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>P3 神力「降下天劫」（定稿 §3.5）：點選一名修士 → 依其境界強制降下結丹／元嬰／飛升劫。</summary>
    public static class TribulationPower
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
                    power.id = Keys.PowerTribulation;
                    power.name = Keys.PowerTribulation;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerTribulation,
                    XiuXianConfig.PowerTribulationIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[降下天劫] Register 例外：" + e);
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
                    ModClass.LogInfo("[降下天劫] 點擊格沒有存活單位");
                    return false;
                }
                bool ok = TribulationSystem.ForceTribulation(actor, "神力");
                if (actor.data != null && actor.isAlive())
                {
                    CultivatorPanel.Show(actor);
                }
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[降下天劫] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}