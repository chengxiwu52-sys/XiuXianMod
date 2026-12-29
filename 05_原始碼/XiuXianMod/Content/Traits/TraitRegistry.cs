using System;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Content.Traits
{
    /// <summary>
    /// 靈根與境界的 ActorTrait 註冊＋掛拔。
    /// 註冊的是「純標記 trait」：不讓原版隨機生成（rate_*=0、spawn_random_trait_allowed=false），
    /// 一切授予都走模組自己的神力／之後的修煉系統，數值放側表（定稿 §2.4-1）。
    /// 本地化 key 照原版規則：typed_id("trait") + "_" + id → trait_&lt;id&gt;、trait_&lt;id&gt;_info。
    /// </summary>
    public static class TraitRegistry
    {
        private static bool _registered;
        private static int _registeredCount;
        private static string _placeholderIcon = "";

        public static int RegisteredCount
        {
            get { return _registeredCount; }
        }

        public static bool RegisterAll()
        {
            if (_registered)
            {
                return true;
            }
            try
            {
                // 1) 分組（原版 UI 用 trait group 分類上色）
                if (!AssetManager.trait_groups.has(Keys.TraitGroupId))
                {
                    ActorTraitGroupAsset group = new ActorTraitGroupAsset();
                    group.id = Keys.TraitGroupId;
                    group.name = Keys.TraitGroupLocale;
                    group.color = "#9B59B6";
                    AssetManager.trait_groups.add(group);
                    ModClass.LogInfo("[Trait] 已註冊 trait 分組：" + Keys.TraitGroupId);
                }

                // 2) 圖示暫時借原版 trait 的 path_icon（P1a 不自製美術；P5 前換成自繪，BACKLOG B-19）
                _placeholderIcon = FindVanillaTraitIcon();

                // 3) 靈根 trait（天/真/異 ×5 系 + 雜 ×1 = 16）
                for (int i = 0; i < RootTable.All.Length; i++)
                {
                    RootDef def = RootTable.All[i];
                    EnsureTrait(def.Id, RarityForRoot(def.Tier), TraitType.Positive);
                }

                // 4) 境界 trait（練氣～大乘 = 8；凡人沒有 trait）
                for (int i = 0; i < RealmTable.All.Length; i++)
                {
                    RealmDef realm = RealmTable.All[i];
                    if (string.IsNullOrEmpty(realm.TraitId))
                    {
                        continue;
                    }
                    EnsureTrait(realm.TraitId, RarityForRealm(realm.Index), TraitType.Other);
                }

                _registered = true;
                ModClass.LogInfo("[Trait] 靈根／境界 trait 註冊完成，共 " + _registeredCount + " 個（圖示暫借：" +
                    (string.IsNullOrEmpty(_placeholderIcon) ? "（無）" : _placeholderIcon) + "）");
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[Trait] RegisterAll 例外：" + e);
                return false;
            }
        }

        private static Rarity RarityForRoot(RootTier pTier)
        {
            switch (pTier)
            {
                case RootTier.Heaven: return Rarity.R3_Legendary;
                case RootTier.True: return Rarity.R2_Epic;
                case RootTier.Dual: return Rarity.R1_Rare;
                default: return Rarity.R0_Normal;
            }
        }

        private static Rarity RarityForRealm(int pRealmIndex)
        {
            if (pRealmIndex >= 7)
            {
                return Rarity.R3_Legendary;
            }
            if (pRealmIndex >= 5)
            {
                return Rarity.R2_Epic;
            }
            if (pRealmIndex >= 3)
            {
                return Rarity.R1_Rare;
            }
            return Rarity.R0_Normal;
        }

        private static string FindVanillaTraitIcon()
        {
            try
            {
                // 優先用原版「不朽」這類代表性的 trait 圖示，避免拿到奇怪圖
                ActorTrait preferred = AssetManager.traits.get("immortal");
                if (preferred != null && !string.IsNullOrEmpty(preferred.path_icon))
                {
                    return preferred.path_icon;
                }
                var list = AssetManager.traits.list;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        ActorTrait t = list[i];
                        if (t != null && !string.IsNullOrEmpty(t.path_icon))
                        {
                            return t.path_icon;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[Trait] 找原版 trait 圖示失敗：" + e.Message);
            }
            return "";
        }

        /// <summary>trait 圖示：美術專項 M0 先只讓天火靈根與練氣境界用自訂測試圖，其餘維持原版佔位。</summary>
        private static string IconForTraitId(string pId)
        {
            if (pId == Keys.RootHeavenFire)
            {
                return ArtAssets.PathIcon(XiuXianConfig.RootHeavenFireIconPath, _placeholderIcon);
            }
            if (pId == Keys.RealmQi)
            {
                return ArtAssets.PathIcon(XiuXianConfig.RealmQiIconPath, _placeholderIcon);
            }
            return _placeholderIcon;
        }

        private static void EnsureTrait(string pId, Rarity pRarity, TraitType pType)
        {
            if (AssetManager.traits.has(pId))
            {
                return;
            }
            ActorTrait t = new ActorTrait();
            t.id = pId;
            t.path_icon = IconForTraitId(pId);
            t.group_id = Keys.TraitGroupId;
            t.rarity = pRarity;
            t.type = pType;

            // 本地化：名稱 trait_<id>、說明 trait_<id>_info
            t.has_locales = true;
            t.has_localized_id = true;
            t.has_description_1 = true;

            // 只由模組授予：關掉原版的所有隨機／遺傳／書本／編輯器入口
            t.spawn_random_trait_allowed = false;
            t.spawn_random_rate = 0;
            t.rate_birth = 0;
            t.rate_inherit = 0;
            t.rate_acquire_grow_up = 0;
            t.is_mutation_box_allowed = false;
            t.can_be_cured = false;
            t.can_be_removed_by_divine_light = false;
            t.can_be_removed_by_accelerated_healing = false;
            t.needs_to_be_explored = false;
            t.show_in_meta_editor = false;
            t.show_for_unlockables_ui = false;
            t.can_be_in_book = false;

            // 可被神力給／拔（我們自己用 addTrait / removeTrait 操作）
            t.can_be_given = true;
            t.can_be_removed = true;

            t.base_stats = new BaseStats();
            AssetManager.traits.add(t);
            _registeredCount++;
        }

        // ------------------------------------------------------------------
        // 掛／拔 trait
        // ------------------------------------------------------------------

        /// <summary>把目標身上的所有靈根 trait 換成抽到的靈根（pRoll 無靈根＝全拔）。</summary>
        public static bool ApplyRoot(Actor pActor, RootRoll pRoll)
        {
            if (pActor == null || pActor.data == null)
            {
                return false;
            }
            try
            {
                for (int i = 0; i < RootTable.All.Length; i++)
                {
                    string id = RootTable.All[i].Id;
                    if (pActor.hasTrait(id))
                    {
                        pActor.removeTrait(id);
                    }
                }
                if (!pRoll.HasRoot)
                {
                    return true;
                }
                bool ok = pActor.addTrait(pRoll.RootId, false);
                if (!ok)
                {
                    ModClass.LogWarning("[Trait] addTrait 失敗（root）：actorId=" + pActor.data.id + " rootId=" + pRoll.RootId);
                }
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[Trait] ApplyRoot 例外：" + e);
                return false;
            }
        }

        /// <summary>P1b 突破用：換境界 trait 並把壽元改成新境界的壽命。</summary>
        public static bool ApplyRealmAndLifespan(Actor pActor, int pRealmIndex)
        {
            bool ok = ApplyRealm(pActor, pRealmIndex);
            if (!ok)
            {
                return false;
            }
            try
            {
                if (pActor != null && pActor.stats != null)
                {
                    pActor.stats["lifespan"] = RealmTable.Get(pRealmIndex).Lifespan;
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[Trait] 改寫壽元失敗（realm=" + pRealmIndex + "）：" + e.Message);
            }
            return true;
        }

        /// <summary>把目標的境界 trait 換成指定境界（凡人＝全拔）。</summary>
        public static bool ApplyRealm(Actor pActor, int pRealmIndex)
        {
            if (pActor == null || pActor.data == null)
            {
                return false;
            }
            try
            {
                RealmDef target = RealmTable.Get(pRealmIndex);
                for (int i = 0; i < RealmTable.All.Length; i++)
                {
                    string traitId = RealmTable.All[i].TraitId;
                    if (string.IsNullOrEmpty(traitId))
                    {
                        continue;
                    }
                    if (pActor.hasTrait(traitId) && traitId != target.TraitId)
                    {
                        pActor.removeTrait(traitId);
                    }
                }
                if (string.IsNullOrEmpty(target.TraitId))
                {
                    return true;
                }
                if (pActor.hasTrait(target.TraitId))
                {
                    return true;
                }
                bool ok = pActor.addTrait(target.TraitId, false);
                if (!ok)
                {
                    ModClass.LogWarning("[Trait] addTrait 失敗（realm）：actorId=" + pActor.data.id + " traitId=" + target.TraitId);
                }
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[Trait] ApplyRealm 例外：" + e);
                return false;
            }
        }
    }
}