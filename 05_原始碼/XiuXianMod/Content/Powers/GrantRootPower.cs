using System;
using XiuXianMod.Content.Traits;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// P1a 神力「賜予靈根」：點選角色 → 洗髓重抽靈根（依 RootTable 的品階分佈，含 70% 抽到無靈根）。
    /// 會更新該角色的靈根 trait 與側表（沒有側表資料則建立一筆預設再寫靈根）。
    /// 註：定稿 §3.5 寫「重抽為指定靈根」；P1a 先做「機率重抽」版本，指定系別／品階的選單留 P1b（已列 BACKLOG B-27）。
    /// </summary>
    public static class GrantRootPower
    {
        private static readonly Random _rng = new Random();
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
                    power.id = Keys.PowerGrantRoot;
                    power.name = Keys.PowerGrantRoot;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerGrantRoot, XiuXianConfig.PowerGrantRootIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[賜予靈根] Register 例外：" + e);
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
                    ModClass.LogInfo("[賜予靈根] 點擊格 " + where + " 沒有存活單位");
                    return false;
                }
                if (!actor.isSapient())
                {
                    ModClass.LogInfo("[賜予靈根] 目標非智慧生物，拒絕 actorId=" + actor.data.id + " name=" + actor.getName());
                    return false;
                }
                CultivatorData data = SideTableSystem.GetOrCreate(actor);
                if (data == null)
                {
                    ModClass.LogWarning("[賜予靈根] 取不到側表資料（世界未就緒？），略過 actorId=" + actor.data.id);
                    return false;
                }
                RootRoll roll = RootTable.Roll(_rng);
                bool traitOk = TraitRegistry.ApplyRoot(actor, roll);
                if (traitOk)
                {
                    SideTableSystem.SetRoot(data, roll);
                }
                else
                {
                    // trait 沒掛上（或舊靈根已拔、新靈根加失敗）→ 側表不能宣稱一個角色身上不存在的靈根。
                    // 目前 ApplyRoot 會先拔光舊靈根再加新的，因此失敗時角色實際上是「無靈根」。
                    RootRoll empty = new RootRoll
                    {
                        RootId = "",
                        Tier = RootTier.None,
                        ElementMask = 0,
                        SpeedMultiplier = RootTable.SpeedNone
                    };
                    roll = empty;
                    SideTableSystem.SetRoot(data, roll);
                    ModClass.LogWarning("[賜予靈根] 掛靈根 trait 失敗，已把側表同步為無靈根 actorId=" + actor.data.id);
                }

                string rootDesc = roll.HasRoot ? roll.RootId : "（無靈根）";
                ModClass.LogInfo("[賜予靈根] actorId=" + actor.data.id + " name=" + actor.getName() +
                    " → " + rootDesc + " tier=" + roll.Tier + " mask=" + roll.ElementMask +
                    " ×" + roll.SpeedMultiplier.ToString("0.0") + " ｜ 側表：" + SideTableSystem.DebugSummary());

                // 順手打開面板讓玩家看到結果
                CultivatorPanel.Show(actor);
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[賜予靈根] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}