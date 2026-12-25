using System.Collections.Generic;

namespace XiuXianMod.Data
{
    /// <summary>境界定義（一列＝定稿 §3.3 境界表的一列）。</summary>
    public sealed class RealmDef
    {
        /// <summary>0＝凡人、1＝練氣 … 8＝大乘。</summary>
        public int Index;
        /// <summary>側表 realmId（凡人＝Keys.RealmMortal）。</summary>
        public string Id;
        /// <summary>對應的 ActorTrait id；凡人沒有 trait → null。</summary>
        public string TraitId;
        /// <summary>顯示名稱的本地化 key（trait_&lt;id&gt;；凡人用 xxm_realm_mortal）。</summary>
        public string NameLocaleKey;
        /// <summary>突破到下一階所需修為（大乘＝進入渡劫的門檻）。</summary>
        public double RequiredCultivation;
        /// <summary>突破基礎成功率（0～1；大乘＝0 代表「不判定，圓滿即入渡劫」）。</summary>
        public double BreakthroughRate;
        /// <summary>壽元（歲）。</summary>
        public float Lifespan;

        /// <summary>是否為最後一個境界（大乘）。</summary>
        public bool IsMax
        {
            get { return Index == RealmTable.MaxIndex; }
        }

        /// <summary>是否「不判突破成功率」（大乘：圓滿直接進渡劫）。</summary>
        public bool HasBreakthroughRate
        {
            get { return BreakthroughRate > 0.0; }
        }
    }

    /// <summary>
    /// 境界表（定稿 §3.3）：凡人 + 8 個境界 trait（練氣～大乘）；渡劫是 status effect，不列在這裡。
    /// 每階再分初／中／後期只影響 P1b 突破節奏，不增加 trait，也先不建表。
    /// </summary>
    public static class RealmTable
    {
        public const int MortalIndex = 0;
        public const int DantianIndex = 4; // 元嬰
        public const int MaxIndex = 8;     // 大乘

        public static readonly RealmDef[] All =
        {
            new RealmDef { Index = 0, Id = Keys.RealmMortal, TraitId = null, NameLocaleKey = Keys.RealmMortal,
                RequiredCultivation = 100, BreakthroughRate = 0.80, Lifespan = 80f },
            new RealmDef { Index = 1, Id = Keys.RealmQi, TraitId = Keys.RealmQi, NameLocaleKey = Keys.TraitLocale(Keys.RealmQi),
                RequiredCultivation = 300, BreakthroughRate = 0.60, Lifespan = 120f },
            new RealmDef { Index = 2, Id = Keys.RealmFoundation, TraitId = Keys.RealmFoundation, NameLocaleKey = Keys.TraitLocale(Keys.RealmFoundation),
                RequiredCultivation = 800, BreakthroughRate = 0.40, Lifespan = 250f },
            new RealmDef { Index = 3, Id = Keys.RealmGoldenCore, TraitId = Keys.RealmGoldenCore, NameLocaleKey = Keys.TraitLocale(Keys.RealmGoldenCore),
                RequiredCultivation = 2000, BreakthroughRate = 0.30, Lifespan = 600f },
            new RealmDef { Index = 4, Id = Keys.RealmNascentSoul, TraitId = Keys.RealmNascentSoul, NameLocaleKey = Keys.TraitLocale(Keys.RealmNascentSoul),
                RequiredCultivation = 5000, BreakthroughRate = 0.20, Lifespan = 1500f },
            new RealmDef { Index = 5, Id = Keys.RealmSpirit, TraitId = Keys.RealmSpirit, NameLocaleKey = Keys.TraitLocale(Keys.RealmSpirit),
                RequiredCultivation = 12000, BreakthroughRate = 0.15, Lifespan = 3000f },
            new RealmDef { Index = 6, Id = Keys.RealmVoid, TraitId = Keys.RealmVoid, NameLocaleKey = Keys.TraitLocale(Keys.RealmVoid),
                RequiredCultivation = 30000, BreakthroughRate = 0.10, Lifespan = 6000f },
            new RealmDef { Index = 7, Id = Keys.RealmBody, TraitId = Keys.RealmBody, NameLocaleKey = Keys.TraitLocale(Keys.RealmBody),
                RequiredCultivation = 80000, BreakthroughRate = 0.08, Lifespan = 12000f },
            new RealmDef { Index = 8, Id = Keys.RealmDacheng, TraitId = Keys.RealmDacheng, NameLocaleKey = Keys.TraitLocale(Keys.RealmDacheng),
                RequiredCultivation = 200000, BreakthroughRate = 0.0, Lifespan = 25000f }
        };

        /// <summary>依索引取境界（超出範圍夾到合法範圍）。</summary>
        public static RealmDef Get(int pIndex)
        {
            if (pIndex < 0)
            {
                return All[0];
            }
            if (pIndex >= All.Length)
            {
                return All[All.Length - 1];
            }
            return All[pIndex];
        }

        // 2-3 效能：每日修煉迴圈每位修士都呼叫 GetById，原本線性掃 9 筆字串比較；改 O(1) 索引。
        private static readonly Dictionary<string, RealmDef> _byId = BuildIndex();

        private static Dictionary<string, RealmDef> BuildIndex()
        {
            var map = new Dictionary<string, RealmDef>(All.Length);
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i] != null && !string.IsNullOrEmpty(All[i].Id))
                {
                    map[All[i].Id] = All[i];
                }
            }
            return map;
        }

        /// <summary>依 id 取境界；查不到回 null。</summary>
        public static RealmDef GetById(string pId)
        {
            if (string.IsNullOrEmpty(pId))
            {
                return null;
            }
            RealmDef def;
            return _byId.TryGetValue(pId, out def) ? def : null;
        }

        /// <summary>依 trait id 找境界索引；不是境界 trait 回 -1。</summary>
        public static int IndexOfTrait(string pTraitId)
        {
            if (string.IsNullOrEmpty(pTraitId))
            {
                return -1;
            }
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].TraitId == pTraitId)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}