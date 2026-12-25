using System;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Items;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>P3 神力「賜法器」（定稿 §3.5／§3.6）：點選一名修士 → 發放一件尚未持有的法器並裝備到原版裝備欄（飛劍→護身玉符→儲物袋）。</summary>
    public static class GrantArtifactPower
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
                    power.id = Keys.PowerGrantArtifact;
                    power.name = Keys.PowerGrantArtifact;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerGrantArtifact,
                    XiuXianConfig.PowerGrantArtifactIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[賜法器] Register 例外：" + e);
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
                    ModClass.LogInfo("[賜法器] 點擊格沒有存活單位");
                    return false;
                }
                CultivatorData data = SideTableSystem.GetOrCreate(actor);
                if (data == null)
                {
                    ModClass.LogWarning("[賜法器] 取不到側表資料 actorId=" + actor.data.id);
                    return false;
                }
                string granted;
                string reason;
                bool ok = ArtifactSystem.GrantNextArtifact(actor, data, out granted, out reason);
                if (ok)
                {
                    SideTableSystem.Flush("power-artifact");
                    CultivatorPanel.Show(actor);
                }
                else
                {
                    ModClass.LogInfo("[賜法器] 未發放 actorId=" + actor.data.id + " 原因=" + reason);
                }
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[賜法器] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}