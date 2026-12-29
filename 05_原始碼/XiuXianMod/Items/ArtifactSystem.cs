using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Items
{
    /// <summary>
    /// P3 法器試點（定稿 §3.6，走原版裝備路線）：
    ///   - 飛劍（武器・遠程 projectile）：短距自動攻擊附近敵對單位。
    ///   - 護身玉符（飾品）：每日小幅回血（週期性護盾／回血概念）。
    ///   - 儲物袋（飾品）：修煉速度 +25%。
    /// 原版沒有消耗品背包，但裝備系統現成；法器用 EquipmentAsset（ScriptableObject）建立，
    /// 由「賜法器」神力裝備到角色身上；美術專項 M4 起三件法器已換自繪圖示與手持貼圖（自訂圖缺失時退回原版模板圖示）。
    /// 為避免依賴 NML 的 ItemAssetCreator（版本相容風險），用反射複製原版模板欄位後改 id/型態（EquipmentAsset 為原版 ItemAsset 衍生類）。
    /// </summary>
    public static class ArtifactSystem
    {
        public const int MaskFlyingSword = 1;
        public const int MaskJadeCharm = 2;
        public const int MaskStorageBag = 4;

        private static bool _assetsReady;
        private static readonly Dictionary<string, EquipmentAsset> _assets = new Dictionary<string, EquipmentAsset>();
        private static readonly int[] _order = { MaskFlyingSword, MaskJadeCharm, MaskStorageBag };
        private static int _giftCount;
        private static int _swordStrikes;
        private static int _charmHeals;
        private static int _effectLogs;
        private static int _failures;

        public static bool AssetsReady { get { return _assetsReady; } }
        public static int GiftCount { get { return _giftCount; } }
        public static int SwordStrikes { get { return _swordStrikes; } }
        public static int CharmHeals { get { return _charmHeals; } }

        public static void Init()
        {
            ResetCounters();
            ModClass.LogInfo("[法器] ArtifactSystem 初始化完成（試點 3 件：飛劍／護身玉符／儲物袋）");
        }

        public static void ResetCounters()
        {
            _giftCount = 0;
            _swordStrikes = 0;
            _charmHeals = 0;
            _effectLogs = 0;
            _failures = 0;
        }

        public static bool EnsureAssets()
        {
            if (_assetsReady)
            {
                return true;
            }
            try
            {
                if (AssetManager.items == null)
                {
                    ModClass.LogWarning("[法器] AssetManager.items 尚未就緒，法器註冊延後");
                    return false;
                }
                _assets[Keys.ArtifactFlyingSword] = CreateArtifact(Keys.ArtifactFlyingSword,
                    EquipmentType.Weapon, WeaponType.Range);
                _assets[Keys.ArtifactJadeCharm] = CreateArtifact(Keys.ArtifactJadeCharm,
                    EquipmentType.Amulet, WeaponType.Melee);
                _assets[Keys.ArtifactStorageBag] = CreateArtifact(Keys.ArtifactStorageBag,
                    EquipmentType.Ring, WeaponType.Melee);
                _assetsReady = _assets.Count == 3;
                for (int i = 0; i < _order.Length; i++)
                {
                    string id = IdForMask(_order[i]);
                    EquipmentAsset a;
                    if (_assets.TryGetValue(id, out a) && a != null)
                    {
                        ModClass.LogInfo("[法器] 裝備已註冊：id=" + a.id + " type=" + a.equipment_type +
                            " attack=" + a.attack_type + " projectile=" + (string.IsNullOrEmpty(a.projectile) ? "（無）" : a.projectile) +
                            " icon=" + (string.IsNullOrEmpty(a.path_icon) ? "（無）" : a.path_icon) +
                            " 手持貼圖數=" + (a.gameplay_sprites != null ? a.gameplay_sprites.Length : 0));
                    }
                }
                return _assetsReady;
            }
            catch (Exception e)
            {
                ModClass.LogError("[法器] EnsureAssets 例外：" + e);
                return false;
            }
        }

        private static EquipmentAsset CreateArtifact(string pId, EquipmentType pType, WeaponType pAttackType)
        {
            if (AssetManager.items.has(pId))
            {
                EquipmentAsset existing = AssetManager.items.get(pId);
                if (existing != null) return existing;
            }
            EquipmentAsset template = FindTemplate(pType);
            EquipmentAsset a = new EquipmentAsset();
            if (template != null)
            {
                CopyItemFields(template, a);
            }
            a.id = pId;
            a.translation_key = pId;
            a.equipment_type = pType;
            a.attack_type = pAttackType;
            a.equipment_value = 100;
            a.cost_gold = 0;
            a.cost_coins_resources = 0;
            a.cost_resource_1 = 0;
            a.cost_resource_2 = 0;
            a.can_be_given = true;
            a.can_be_removed = true;
            a.show_in_meta_editor = false;
            a.show_for_unlockables_ui = false;
            a.needs_to_be_explored = false;
            a.unlocked_with_achievement = false;
            a.show_in_knowledge_window = false;
            a.achievement_id = "";
            a.pool = "";
            a.is_pool_weapon = false;
            a.item_modifier_ids = new string[0];
            a.item_modifiers = new ItemModAsset[0];
            a.name_templates = new List<string>();
            a.action_special_effect = null;
            a.action_attack_target = null;
            if (pType == EquipmentType.Weapon && pAttackType == WeaponType.Range && string.IsNullOrEmpty(a.projectile))
            {
                a.projectile = FindAnyProjectileId();
            }
            if (a.base_stats == null)
            {
                a.base_stats = new BaseStats();
            }
            // 美術專項 M4：三件法器都換自訂圖示（ArtAssets 檢查自訂圖真載得到才換；否則退回模板原版圖示）。
            if (pId == Keys.ArtifactFlyingSword)
            {
                ApplyCustomArt(a, XiuXianConfig.ArtifactFlyingSwordIconPath);
            }
            else if (pId == Keys.ArtifactJadeCharm)
            {
                ApplyCustomArt(a, XiuXianConfig.ArtifactJadeCharmIconPath);
            }
            else if (pId == Keys.ArtifactStorageBag)
            {
                ApplyCustomArt(a, XiuXianConfig.ArtifactStorageBagIconPath);
            }
            EquipmentAsset added = AssetManager.items.add(a);
            return added ?? a;
        }

        /// <summary>
        /// 美術專項 M4：換自訂法器圖示。除 UI 圖示 path_icon 外，還要補「手持貼圖」gameplay_sprites
        /// （原版在 loadSprites 只替 is_pool_weapon 的武器的填 gameplay_sprites，直接 Clone 來的武器這裡是 null，
        /// 一裝備就會在 ItemRendering.getItemMainSpriteFrame 取得空陣列而丟例外、整個渲染員錯誤畫面）。
        /// 自訂圖存在時：手持貼圖用同一張 28×28 法器圖（不染色、不播動畫）；自訂圖不存在時：沿用模板武器圖，並確保手持貼圖非空。
        /// </summary>
        private static void ApplyCustomArt(EquipmentAsset a, string pIconKey)
        {
            string fallbackIcon = a.path_icon;
            a.path_icon = ArtAssets.PathIcon(pIconKey, fallbackIcon);
            Sprite icon = ArtAssets.TryCustom(pIconKey);
            if (icon == null)
            {
                EnsureGameplaySprites(a);
                return;
            }
            a.path_gameplay_sprite = pIconKey;
            a.gameplay_sprites = new Sprite[] { icon };
            a.colored = false;
            a.animated = false;
        }

        private static void EnsureGameplaySprites(EquipmentAsset a)
        {
            try
            {
                if (a.gameplay_sprites != null && a.gameplay_sprites.Length > 0)
                {
                    return;
                }
                var list = AssetManager.items != null ? AssetManager.items.list : null;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        EquipmentAsset e = list[i];
                        if (e == null || ReferenceEquals(e, a) || e.gameplay_sprites == null || e.gameplay_sprites.Length == 0)
                        {
                            continue;
                        }
                        if (e.colored || e.animated)
                        {
                            continue;
                        }
                        a.gameplay_sprites = e.gameplay_sprites;
                        a.path_gameplay_sprite = e.path_gameplay_sprite;
                        a.colored = false;
                        a.animated = false;
                        return;
                    }
                }
                Sprite[] fallback = SpriteTextureLoader.getSpriteList("items/weapons/w_sword");
                if (fallback != null && fallback.Length > 0)
                {
                    a.gameplay_sprites = fallback;
                    a.path_gameplay_sprite = "items/weapons/w_sword";
                    a.colored = false;
                    a.animated = false;
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[法器] EnsureGameplaySprites 例外（id=" + a.id + "）：" + e.Message);
            }
        }

        private static EquipmentAsset FindTemplate(EquipmentType pType)
        {
            try
            {
                var list = AssetManager.items.list;
                if (list == null) return null;
                EquipmentAsset fallback = null;
                for (int i = 0; i < list.Count; i++)
                {
                    EquipmentAsset e = list[i];
                    if (e == null || e.equipment_type != pType) continue;
                    if (!string.IsNullOrEmpty(e.path_icon))
                    {
                        if (pType != EquipmentType.Weapon) return e;
                        if (e.attack_type == WeaponType.Range) return e;
                        if (fallback == null) fallback = e;
                    }
                }
                return fallback;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[法器] FindTemplate 例外（type=" + pType + "）：" + e.Message);
                return null;
            }
        }

        private static void CopyItemFields(ItemAsset pSrc, ItemAsset pDst)
        {
            try
            {
                FieldInfo[] fields = typeof(ItemAsset).GetFields(BindingFlags.Public | BindingFlags.Instance);
                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo f = fields[i];
                    if (f == null || f.IsStatic) continue;
                    string n = f.Name;
                    if (n == "id" || n == "translation_key" || n == "_hashcode" || n == "_index" ||
                        n == "equipment_type" || n == "attack_type" || n == "cached_sprite" || n == "name_templates")
                    {
                        continue;
                    }
                    try { f.SetValue(pDst, f.GetValue(pSrc)); } catch { }
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[法器] CopyItemFields 例外：" + e.Message);
            }
        }

        private static string FindAnyProjectileId()
        {
            try
            {
                var list = AssetManager.projectiles != null ? AssetManager.projectiles.list : null;
                if (list == null) return "";
                for (int i = 0; i < list.Count; i++)
                {
                    ProjectileAsset p = list[i];
                    if (p != null && !string.IsNullOrEmpty(p.id))
                    {
                        string id = p.id;
                        if (id == "arrow" || id == "fireball" || id == "bolt") return id;
                        if (i == 0) return id;
                    }
                }
                if (list.Count > 0 && list[0] != null) return list[0].id ?? "";
            }
            catch { }
            return "";
        }

        public static string IdForMask(int pMask)
        {
            if (pMask == MaskFlyingSword) return Keys.ArtifactFlyingSword;
            if (pMask == MaskJadeCharm) return Keys.ArtifactJadeCharm;
            if (pMask == MaskStorageBag) return Keys.ArtifactStorageBag;
            return "";
        }

        public static List<string> GetOwnedLocaleKeys(int pMask)
        {
            var keys = new List<string>();
            if ((pMask & MaskFlyingSword) != 0) keys.Add(Keys.ArtifactFlyingSword);
            if ((pMask & MaskJadeCharm) != 0) keys.Add(Keys.ArtifactJadeCharm);
            if ((pMask & MaskStorageBag) != 0) keys.Add(Keys.ArtifactStorageBag);
            return keys;
        }

        /// <summary>賜法器神力：依序發放尚未持有的法器（飛劍→護身玉符→儲物袋），並實際裝到原版裝備欄。</summary>
        public static bool GrantNextArtifact(Actor pActor, CultivatorData pData, out string pGrantedId, out string pFailReason)
        {
            pGrantedId = "";
            pFailReason = "";
            if (pActor == null || pActor.data == null || pData == null)
            {
                pFailReason = "目標無效";
                return false;
            }
            if (!EnsureAssets())
            {
                pFailReason = "法器資產尚未註冊";
                return false;
            }
            int bit = 0;
            for (int i = 0; i < _order.Length; i++)
            {
                if ((pData.artifactMask & _order[i]) == 0)
                {
                    bit = _order[i];
                    break;
                }
            }
            if (bit == 0)
            {
                pFailReason = "已持有全部 3 件法器";
                return false;
            }
            string id = IdForMask(bit);
            EquipmentAsset asset;
            if (!_assets.TryGetValue(id, out asset) || asset == null)
            {
                pFailReason = "找不到法器資產：" + id;
                return false;
            }
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.items == null)
                {
                    pFailReason = "世界裝備管理器尚未就緒";
                    return false;
                }
                if (pActor.equipment == null)
                {
                    pFailReason = "目標沒有原版裝備欄";
                    return false;
                }
                Item item = world.items.newItem(asset);
                if (item == null)
                {
                    pFailReason = "newItem 回傳 null";
                    return false;
                }
                pActor.equipment.setItem(item, pActor);
                pData.artifactMask |= bit;
                _giftCount++;
                pGrantedId = id;
                ModClass.LogInfo("[法器] 賜法器 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 發放=" + id + " 裝備欄=" + asset.equipment_type + " 已持有mask=" + pData.artifactMask +
                    "（累計發放=" + _giftCount + "）");
                return true;
            }
            catch (Exception e)
            {
                _failures++;
                pFailReason = "裝備法器例外：" + e.Message;
                ModClass.LogError("[法器] GrantNextArtifact 例外（actorId=" + pActor.data.id + " id=" + id + "）：" + e);
                return false;
            }
        }

        /// <summary>儲物袋：修煉速度倍率（每日修煉直接乘，不需要額外事件）。</summary>
        public static double GetCultivationMultiplier(CultivatorData pData)
        {
            if (pData != null && (pData.artifactMask & MaskStorageBag) != 0)
            {
                return XiuXianConfig.ArtifactStorageBagCultivationMultiplier;
            }
            return 1.0;
        }

        /// <summary>每日法器效果：護身玉符回血、飛劍週期性短距自動攻擊。只有持有法器者才會進來（事件驅動，成本低）。</summary>
        public static void OnGameDay(Actor pActor, CultivatorData pData, long pDayKey)
        {
            if (pActor == null || pActor.data == null || pData == null || pData.artifactMask == 0)
            {
                return;
            }
            try
            {
                if (!pActor.isAlive())
                {
                    return;
                }
                if ((pData.artifactMask & MaskJadeCharm) != 0)
                {
                    int cur = pActor.getHealth();
                    int max = pActor.getMaxHealth();
                    if (max > 0 && cur > 0 && cur < max)
                    {
                        int heal = (int)Math.Ceiling(max * XiuXianConfig.ArtifactJadeCharmHealPercent);
                        if (heal > 0)
                        {
                            pActor.restoreHealth(heal);
                            _charmHeals++;
                            _effectLogs++;
                            if (_effectLogs <= 8)
                            {
                                ModClass.LogInfo("[法器] 護身玉符回血 actorId=" + pActor.data.id + " +" + heal +
                                    " HP（" + cur + "→" + pActor.getHealth() + "/" + max + "）");
                            }
                        }
                    }
                }
                if ((pData.artifactMask & MaskFlyingSword) != 0 &&
                    (pDayKey % XiuXianConfig.ArtifactSwordIntervalDays) == 0)
                {
                    TrySwordStrike(pActor);
                }
            }
            catch (Exception e)
            {
                _failures++;
                if (_failures <= 5)
                {
                    ModClass.LogWarning("[法器] OnGameDay 例外：" + e.Message);
                }
            }
        }

        private static void TrySwordStrike(Actor pOwner)
        {
            MapBox world = MapBox.instance;
            var list = world != null && world.units != null ? world.units.units_only_alive : null;
            if (list == null || pOwner.current_tile == null)
            {
                return;
            }
            WorldTile tile = pOwner.current_tile;
            int range = XiuXianConfig.ArtifactSwordAttackRange;
            int rangeSq = range * range;
            Actor best = null;
            int bestDist = int.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                Actor other = list[i];
                if (other == null || other.data == null || !other.isAlive() || ReferenceEquals(other, pOwner))
                {
                    continue;
                }
                if (other.current_tile == null) continue;
                if (other.isSapient())
                {
                    bool sameKingdom = false;
                    try { sameKingdom = pOwner.isSameKingdom(other); } catch { sameKingdom = false; }
                    if (sameKingdom) continue;
                }
                int dx = other.current_tile.x - tile.x;
                int dy = other.current_tile.y - tile.y;
                int d2 = dx * dx + dy * dy;
                if (d2 > rangeSq || d2 >= bestDist) continue;
                bestDist = d2;
                best = other;
            }
            if (best == null)
            {
                return;
            }
            int maxHp = best.getMaxHealth();
            // P4 劍宗：飛劍傷害 +25%
            double sectDamageMult = SectSystem.GetSwordDamageMultiplier(pOwner);
            int dmg = Math.Max(1, (int)Math.Ceiling(maxHp * XiuXianConfig.ArtifactSwordDamagePercent * sectDamageMult));
            best.getHit(dmg, true, AttackType.Other, pOwner, false, false, false);
            _swordStrikes++;
            _effectLogs++;
            if (_effectLogs <= 8)
            {
                ModClass.LogInfo("[法器] 飛劍自動攻擊 ownerId=" + pOwner.data.id + " → targetId=" + best.data.id +
                    " name=" + SafeName(best) + " 傷害=" + dmg + " 距離平方=" + bestDist);
            }
        }

        private static string SafeName(Actor pActor)
        {
            try { return pActor.getName() ?? "?"; } catch { return "?"; }
        }

        public static string DebugSummary()
        {
            return "法器資產=" + (_assetsReady ? "3" : "0") + " 發放=" + _giftCount +
                " 飛劍攻擊=" + _swordStrikes + " 玉符回血=" + _charmHeals;
        }
    }
}