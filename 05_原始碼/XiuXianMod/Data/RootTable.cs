using System;
using System.Collections.Generic;

namespace XiuXianMod.Data
{
    /// <summary>靈根品階（數字越大越好；None＝無靈根）。</summary>
    public enum RootTier
    {
        None = 0,    // 偽靈根／無靈根（×0，不可修煉）
        Mixed = 1,   // 雜靈根（三系以上，×0.8）
        Dual = 2,    // 異靈根（雙系，×1.4）
        True = 3,    // 真靈根（單系，×2.0）
        Heaven = 4   // 天靈根（單系極品，×3.0）
    }

    /// <summary>靈根的一筆定義（「5 系 × 品階」＋雜靈根；id 同時是 ActorTrait id）。</summary>
    public sealed class RootDef
    {
        /// <summary>靈根 id＝trait id（例如 xxm_root_heaven_fire）。</summary>
        public string Id;
        public RootTier Tier;
        /// <summary>單系靈根的五行 bit；雜靈根為 0（組合記在側表 elementMask）。</summary>
        public int PrimaryMask;
        /// <summary>修煉速度倍率（定稿 §3.3）。</summary>
        public float SpeedMultiplier;
        /// <summary>此品階的總出現率（同一品階各系平分；雜靈根只有一筆）。</summary>
        public double Probability;
    }

    /// <summary>一次靈根抽定的結果（要寫進側表與 trait 的資料）。</summary>
    public struct RootRoll
    {
        /// <summary>靈根 trait id；空字串＝無靈根。</summary>
        public string RootId;
        public RootTier Tier;
        /// <summary>五行 bitmask（金 1、木 2、水 4、火 8、土 16）。</summary>
        public int ElementMask;
        public float SpeedMultiplier;

        public bool HasRoot
        {
            get { return !string.IsNullOrEmpty(RootId) && Tier != RootTier.None; }
        }
    }

    /// <summary>
    /// 靈根表：品階機率、五行 bitmask、修煉倍率（定稿 §3.3）。
    /// 合計可修煉人口＝30%（天 0.1%＋真 0.9%＋異 4%＋雜 25%），其餘 70% 無靈根。
    /// </summary>
    public static class RootTable
    {
        // 五行 bit（ElementCount = 5）
        public const int ElementMetal = 1 << 0; // 1
        public const int ElementWood = 1 << 1;  // 2
        public const int ElementWater = 1 << 2; // 4
        public const int ElementFire = 1 << 3;  // 8
        public const int ElementEarth = 1 << 4; // 16
        public const int ElementAllMask = ElementMetal | ElementWood | ElementWater | ElementFire | ElementEarth; // 31
        public const int ElementCount = 5;

        // 品階出現率（定稿 §3.3；天/真/異再平分給 5 系）
        public const double ProbHeaven = 0.001; // 0.1%
        public const double ProbTrue = 0.009;   // 0.9%
        public const double ProbDual = 0.04;    // 4%
        public const double ProbMixed = 0.25;   // 25%
        public const double ProbNone = 1.0 - ProbHeaven - ProbTrue - ProbDual - ProbMixed; // 70%

        // 修煉速度倍率
        public const float SpeedHeaven = 3.0f;
        public const float SpeedTrue = 2.0f;
        public const float SpeedDual = 1.4f;
        public const float SpeedMixed = 0.8f;
        public const float SpeedNone = 0f;

        private static readonly int[] _elementMasks =
        {
            ElementMetal, ElementWood, ElementWater, ElementFire, ElementEarth
        };

        private static readonly string[] _elementLocaleKeys =
        {
            Keys.ElementMetal, Keys.ElementWood, Keys.ElementWater, Keys.ElementFire, Keys.ElementEarth
        };

        public static readonly RootDef[] All = BuildAll();
        // 2-3 效能：Get 原本線性掃 16 筆＋字串比較，5000 人每日 5000 次呼叫佔掃描段約 3 ms；改 O(1) 索引。
        private static readonly Dictionary<string, RootDef> _byId = BuildIndex();

        private static Dictionary<string, RootDef> BuildIndex()
        {
            var map = new Dictionary<string, RootDef>(All.Length);
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i] != null && !string.IsNullOrEmpty(All[i].Id))
                {
                    map[All[i].Id] = All[i];
                }
            }
            return map;
        }

        private static RootDef[] BuildAll()
        {
            var list = new List<RootDef>();

            // 天靈根（單系 ×3.0）
            AddSingleTier(list, RootTier.Heaven, SpeedHeaven, ProbHeaven / 5.0, new[]
            {
                Keys.RootHeavenMetal, Keys.RootHeavenWood, Keys.RootHeavenWater, Keys.RootHeavenFire, Keys.RootHeavenEarth
            });
            // 真靈根（單系 ×2.0）
            AddSingleTier(list, RootTier.True, SpeedTrue, ProbTrue / 5.0, new[]
            {
                Keys.RootTrueMetal, Keys.RootTrueWood, Keys.RootTrueWater, Keys.RootTrueFire, Keys.RootTrueEarth
            });
            // 異靈根（雙系 ×1.4；以主系命名，副系記在 elementMask）
            AddSingleTier(list, RootTier.Dual, SpeedDual, ProbDual / 5.0, new[]
            {
                Keys.RootDualMetal, Keys.RootDualWood, Keys.RootDualWater, Keys.RootDualFire, Keys.RootDualEarth
            });
            // 雜靈根（三系以上 ×0.8；單一 trait）
            list.Add(new RootDef
            {
                Id = Keys.RootMixed,
                Tier = RootTier.Mixed,
                PrimaryMask = 0,
                SpeedMultiplier = SpeedMixed,
                Probability = ProbMixed
            });
            return list.ToArray();
        }

        private static void AddSingleTier(List<RootDef> pList, RootTier pTier, float pSpeed, double pProb, string[] pIds)
        {
            for (int i = 0; i < ElementCount; i++)
            {
                pList.Add(new RootDef
                {
                    Id = pIds[i],
                    Tier = pTier,
                    PrimaryMask = _elementMasks[i],
                    SpeedMultiplier = pSpeed,
                    Probability = pProb
                });
            }
        }

        public static RootDef Get(string pId)
        {
            if (string.IsNullOrEmpty(pId))
            {
                return null;
            }
            RootDef def;
            return _byId.TryGetValue(pId, out def) ? def : null;
        }

        /// <summary>取得某一品階、某一系（pElementIndex 0..4）的單系 RootDef。</summary>
        public static RootDef GetSingle(RootTier pTier, int pElementIndex)
        {
            if (pTier == RootTier.None || pTier == RootTier.Mixed)
            {
                return null;
            }
            if (pElementIndex < 0 || pElementIndex >= ElementCount)
            {
                return null;
            }
            for (int i = 0; i < All.Length; i++)
            {
                RootDef d = All[i];
                if (d.Tier == pTier && d.PrimaryMask == _elementMasks[pElementIndex])
                {
                    return d;
                }
            }
            return null;
        }

        /// <summary>依定稿 §3.3 的分佈抽一次靈根（pRng 由呼叫端提供，方便測試固定種子）。</summary>
        public static RootRoll Roll(Random pRng)
        {
            if (pRng == null)
            {
                pRng = new Random();
            }
            double r = pRng.NextDouble();
            if (r < ProbHeaven)
            {
                return RollSingle(RootTier.Heaven, pRng);
            }
            r -= ProbHeaven;
            if (r < ProbTrue)
            {
                return RollSingle(RootTier.True, pRng);
            }
            r -= ProbTrue;
            if (r < ProbDual)
            {
                return RollDual(pRng);
            }
            r -= ProbDual;
            if (r < ProbMixed)
            {
                return RollMixed(pRng);
            }
            return new RootRoll
            {
                RootId = "",
                Tier = RootTier.None,
                ElementMask = 0,
                SpeedMultiplier = SpeedNone
            };
        }

        private static RootRoll RollSingle(RootTier pTier, Random pRng)
        {
            int idx = pRng.Next(ElementCount);
            RootDef def = GetSingle(pTier, idx);
            return new RootRoll
            {
                RootId = def != null ? def.Id : "",
                Tier = pTier,
                ElementMask = _elementMasks[idx],
                SpeedMultiplier = def != null ? def.SpeedMultiplier : SpeedNone
            };
        }

        private static RootRoll RollDual(Random pRng)
        {
            int primary = pRng.Next(ElementCount);
            int offset = 1 + pRng.Next(ElementCount - 1); // 1..4
            int secondary = (primary + offset) % ElementCount;
            RootDef def = GetSingle(RootTier.Dual, primary);
            return new RootRoll
            {
                RootId = def != null ? def.Id : "",
                Tier = RootTier.Dual,
                ElementMask = _elementMasks[primary] | _elementMasks[secondary],
                SpeedMultiplier = SpeedDual
            };
        }

        private static RootRoll RollMixed(Random pRng)
        {
            int count = 3 + pRng.Next(ElementCount - 2); // 3..5 系
            // 洗牌索引後取前 count 個
            int[] order = { 0, 1, 2, 3, 4 };
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = pRng.Next(i + 1);
                int tmp = order[i];
                order[i] = order[j];
                order[j] = tmp;
            }
            int mask = 0;
            for (int i = 0; i < count; i++)
            {
                mask |= _elementMasks[order[i]];
            }
            return new RootRoll
            {
                RootId = Keys.RootMixed,
                Tier = RootTier.Mixed,
                ElementMask = mask,
                SpeedMultiplier = SpeedMixed
            };
        }

        /// <summary>把存檔讀到的 elementMask 修成與品階相符的合法值（髒資料清理用）。</summary>
        public static int NormalizeMask(RootDef pDef, int pMask)
        {
            if (pDef == null || pDef.Tier == RootTier.None)
            {
                return 0;
            }
            int mask = pMask & ElementAllMask;
            if (pDef.Tier == RootTier.Heaven || pDef.Tier == RootTier.True)
            {
                return pDef.PrimaryMask;
            }
            if (pDef.Tier == RootTier.Dual)
            {
                // 異靈根必須剛好兩系且含主系：多出來的系要剃掉（存檔髒資料可能是 3～5 系）。
                int primary = pDef.PrimaryMask;
                if (primary == 0)
                {
                    return 0;
                }
                int secondary = 0;
                for (int i = 0; i < ElementCount; i++)
                {
                    int bit = _elementMasks[i];
                    if (bit != primary && (mask & bit) != 0)
                    {
                        secondary = bit;
                        break;
                    }
                }
                if (secondary == 0)
                {
                    // 原本沒有副系（或只有主系）：補第一個不是主系的系
                    for (int i = 0; i < ElementCount; i++)
                    {
                        if (_elementMasks[i] != primary)
                        {
                            secondary = _elementMasks[i];
                            break;
                        }
                    }
                }
                return primary | secondary;
            }
            // 雜靈根：三系以上
            while (CountElements(mask) < 3)
            {
                for (int i = 0; i < ElementCount; i++)
                {
                    if ((mask & _elementMasks[i]) == 0)
                    {
                        mask |= _elementMasks[i];
                        break;
                    }
                }
            }
            return mask;
        }

        public static bool HasElement(int pMask, int pElementBit)
        {
            return (pMask & pElementBit) != 0;
        }

        public static int CountElements(int pMask)
        {
            int n = 0;
            for (int i = 0; i < ElementCount; i++)
            {
                if ((pMask & _elementMasks[i]) != 0)
                {
                    n++;
                }
            }
            return n;
        }

        /// <summary>回傳五行 bit 對應的本地化 key 清單（順序：金木水火土）。</summary>
        public static List<string> ElementLocaleKeys(int pMask)
        {
            var keys = new List<string>();
            for (int i = 0; i < ElementCount; i++)
            {
                if ((pMask & _elementMasks[i]) != 0)
                {
                    keys.Add(_elementLocaleKeys[i]);
                }
            }
            return keys;
        }
    }
}