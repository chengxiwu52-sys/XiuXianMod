using System;
using XiuXianMod.Content.StatusEffects;
using XiuXianMod.Content.Traits;
using XiuXianMod.Content.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// 【P1a 開發測試神力】點選角色 → 修為 +100，並依 RealmTable 直接升階（不判突破成功率、不渡劫傷害）。
    /// 目的：P1a 只有資料層，還沒有 CultivationSystem／BreakthroughSystem，需要一個入口把「境界 trait＋側表」
    /// 推到各境界，才能驗收 1a-1「存讀 3 次靈根／境界／修為一致」與 1a-3「死亡清理」。
    /// P1b 做正式修煉累積與突破判定後，這顆神力會被 FastForwardTool 取代或移除（BACKLOG B-28）。
    /// 大乘圓滿時會掛上「渡劫」status（P1a 只驗證 status 可掛，不做天劫／飛升）。
    /// </summary>
    public static class DevAdvancePower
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
                    power.id = Keys.PowerDevAdvance;
                    power.name = Keys.PowerDevAdvance;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerDevAdvance, XiuXianConfig.PowerDevAdvanceIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[測試推進] Register 例外：" + e);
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
                    ModClass.LogInfo("[測試推進] 點擊格 " + where + " 沒有存活單位");
                    return false;
                }
                CultivatorData data = SideTableSystem.GetOrCreate(actor);
                if (data == null)
                {
                    ModClass.LogWarning("[測試推進] 取不到側表資料（世界未就緒？），略過 actorId=" + actor.data.id);
                    return false;
                }

                RealmDef realm = RealmTable.GetById(data.realmId);
                if (realm == null)
                {
                    realm = RealmTable.Get(RealmTable.MortalIndex);
                }
                int currentIndex = realm.Index;
                double cultivation = data.cultivation + XiuXianConfig.DevAdvanceCultivationStep;

                int guard = 0;
                while (realm.RequiredCultivation > 0 && cultivation >= realm.RequiredCultivation && guard < 32)
                {
                    guard++;
                    if (realm.Index >= RealmTable.MaxIndex)
                    {
                        // 大乘圓滿 → 進入「渡劫」狀態（P1a 只掛 status，不判飛升）
                        cultivation = realm.RequiredCultivation;
                        bool applied = StatusRegistry.ApplyTribulation(actor);
                        ModClass.LogInfo("[測試推進] actorId=" + actor.data.id + " 大乘圓滿 → 掛渡劫 status 結果=" + applied);
                        break;
                    }
                    int nextIndex = realm.Index + 1;
                    RealmDef next = RealmTable.Get(nextIndex);
                    bool traitOk = TraitRegistry.ApplyRealmAndLifespan(actor, nextIndex);
                    if (!traitOk)
                    {
                        TraitRegistry.ApplyRealm(actor, realm.Index);
                        ModClass.LogWarning("[測試推進] 升階取消：境界 trait 套用失敗 actorId=" + actor.data.id +
                            " " + realm.Id + " → " + next.Id + "，側表維持原境界");
                        break;
                    }
                    cultivation -= realm.RequiredCultivation;
                    currentIndex = nextIndex;
                    ModClass.LogInfo("[測試推進] actorId=" + actor.data.id + " name=" + actor.getName() +
                        " 升階：" + realm.Id + " → " + next.Id + "（剩餘修為 " + cultivation.ToString("0.0") + "，壽元→" + next.Lifespan + "）");
                    realm = next;
                }

                SideTableSystem.SetRealmAndCultivation(data, currentIndex, cultivation);
                ModClass.LogInfo("[測試推進] actorId=" + actor.data.id + " realm=" + RealmTable.Get(currentIndex).Id +
                    " cultivation=" + cultivation.ToString("0.0") + " ｜ 側表：" + SideTableSystem.DebugSummary());

                CultivatorPanel.Show(actor);
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[測試推進] OnPowerClicked 例外：" + e);
                return false;
            }
        }

        }
}