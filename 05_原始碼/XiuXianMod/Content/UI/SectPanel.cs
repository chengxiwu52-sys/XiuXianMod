using System;
using System.Collections.Generic;
using System.Text;
using NeoModLoader.General;
using UnityEngine;
using UnityEngine.UI;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.UI
{
    /// <summary>
    /// P4 宗門面板：自建 Canvas（與修士面板同款暖棕金邊風格，點一下關閉）。
    /// 可指定王國顯示單一宗門詳情，或顯示全部宗門概覽；同時把內容印到 Player.log（[宗門面板]）。
    /// </summary>
    public static class SectPanel
    {
        private static GameObject _canvasGo;
        private static GameObject _panelGo;
        private static Text _text;
        private const int MaxListedSects = 6;

        public static void Show(Kingdom pFocus)
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null)
                {
                    ModClass.LogInfo("[宗門面板] 世界尚未就緒，略過");
                    return;
                }
                SectSystem.EnsureFreshForPanel();
                string info = pFocus != null ? BuildKingdomInfo(pFocus) : BuildOverview(world);
                ModClass.LogInfo("[宗門面板] " + info.Replace("\r", "").Replace("\n", " ｜ "));

                EnsureUi();
                if (_text == null || _panelGo == null)
                {
                    ModClass.LogError("[宗門面板] UI 尚未建立成功，無法顯示面板");
                    return;
                }
                _text.text = "【" + LM.Get(Keys.WindowSectTitle) + "】\n" + info + "\n" + LM.Get(Keys.PanelCloseHint);
                _panelGo.SetActive(true);
                _panelGo.transform.SetAsLastSibling();
                ModClass.LogInfo("[宗門面板] 面板已顯示（自建 Canvas）");
            }
            catch (Exception e)
            {
                ModClass.LogError("[宗門面板] Show 例外：" + e);
            }
        }

        public static void Hide(string pReason)
        {
            try
            {
                if (_panelGo != null && _panelGo.activeSelf)
                {
                    _panelGo.SetActive(false);
                    ModClass.LogInfo("[宗門面板] 已關閉（" + pReason + "）");
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門面板] Hide 例外：" + e.Message);
            }
        }

        private static string BuildOverview(MapBox pWorld)
        {
            var sb = new StringBuilder();
            List<Kingdom> sects = SectSystem.GetSectKingdoms(pWorld);
            sb.AppendLine(LM.Get(Keys.SectPanelSummary) + ": " + sects.Count + " / " + SectSystem.LocalizedSummary());
            if (sects.Count == 0)
            {
                sb.AppendLine(LM.Get(Keys.SectPanelNoSect));
                return sb.ToString();
            }
            int limit = Math.Min(sects.Count, MaxListedSects);
            for (int i = 0; i < limit; i++)
            {
                if (i > 0) sb.AppendLine("────────────");
                AppendKingdom(sb, pWorld, sects[i], false);
            }
            if (sects.Count > limit)
            {
                sb.AppendLine(LM.Get(Keys.SectPanelTooMany) + " (+" + (sects.Count - limit) + ")");
            }
            return sb.ToString();
        }

        private static string BuildKingdomInfo(Kingdom pKingdom)
        {
            var sb = new StringBuilder();
            if (pKingdom == null || !SectSystem.HasSect(pKingdom))
            {
                sb.AppendLine(LM.Get(Keys.SectPanelNoSect));
                return sb.ToString();
            }
            AppendKingdom(sb, MapBox.instance, pKingdom, true);
            return sb.ToString();
        }

        private static void AppendKingdom(StringBuilder sb, MapBox pWorld, Kingdom pKingdom, bool pDetail)
        {
            string kname = SectSystem.GetKingdomName(pKingdom);
            long leaderId = SectSystem.GetLeaderActorId(pKingdom);
            int path = SectSystem.GetPath(pKingdom);
            int elders = SectSystem.GetLastElders(pKingdom);
            int inner = SectSystem.GetLastInner(pKingdom);
            int outer = SectSystem.GetLastOuter(pKingdom);
            int pop = SectSystem.GetLastPop(pKingdom);
            int cult = SectSystem.GetLastCultivators(pKingdom);
            int jin = SectSystem.GetLastJin(pKingdom);
            bool declining = SectSystem.IsDeclining(pKingdom);
            int wars = SectSystem.GetWarsFought(pKingdom);
            int activeWars = SectSystem.GetActiveWars(pKingdom);

            sb.AppendLine(Line(Keys.SectPanelKingdom, kname));
            string leaderName = LM.Get(Keys.SectPanelNone);
            string leaderRealm = "";
            if (leaderId > 0)
            {
                Actor leader = FindActor(pWorld, leaderId);
                if (leader != null)
                {
                    leaderName = leader.getName() + "（#" + leaderId + "）";
                    CultivatorData ld = SideTableSystem.FindCached(leaderId);
                    if (ld != null && ld.realmRef != null)
                    {
                        string rn = LM.Get(ld.realmRef.NameLocaleKey);
                        leaderRealm = string.IsNullOrEmpty(rn) ? ld.realmRef.Id : rn;
                    }
                }
                else
                {
                    leaderName = "#" + leaderId;
                }
            }
            sb.AppendLine(Line(Keys.SectPanelLeader, leaderName + (string.IsNullOrEmpty(leaderRealm) ? "" : " / " + leaderRealm)));
            sb.AppendLine(Line(Keys.SectPanelPath, LM.Get(SectSystem.GetPathLocaleKey(path))));
            sb.AppendLine(Line(Keys.SectPanelElders, elders.ToString()));
            sb.AppendLine(Line(Keys.SectPanelInner, inner.ToString()));
            sb.AppendLine(Line(Keys.SectPanelOuter, outer + " (" + LM.Get(Keys.SectPanelKingdom) + " " + pop +
                " / " + LM.Get(Keys.PanelRealm) + " " + LM.Get(Keys.SectPanelAboveQi) + " " + cult +
                " / " + LM.Get(Keys.SectPanelAboveJin) + " " + jin + ")"));
            sb.AppendLine(Line(Keys.SectPanelFounded, SectSystem.GetFoundedYear(pKingdom) + LM.Get(Keys.SectPanelYearUnit)));
            sb.AppendLine(Line(Keys.SectPanelStatus,
                LM.Get(declining ? Keys.SectPanelDeclining : Keys.SectPanelActive) +
                (declining ? " (" + LM.Get(Keys.SectPanelVacantPrefix) + " " + SectSystem.GetVacantDays(pKingdom) + " " +
                    LM.Get(Keys.PanelDayUnit) + ")" : "")));
            sb.AppendLine(Line(Keys.SectPanelWars, wars + " (" + LM.Get(Keys.SectPanelActive) + " " + activeWars + ")"));
            if (pDetail)
            {
                int veins = SectSystem.CountVeinTiles(pWorld, pKingdom);
                sb.AppendLine(Line(Keys.SectPanelVeins, veins.ToString()));
                sb.AppendLine(LM.Get(Keys.PanelSect) + ": " + SectSystem.LocalizedSummary());
            }
        }

        private static string Line(string pKey, string pValue)
        {
            string label = LM.Get(pKey);
            return (string.IsNullOrEmpty(label) ? pKey : label) + ": " + (pValue ?? "");
        }

        private static Actor FindActor(MapBox pWorld, long pActorId)
        {
            try
            {
                var list = pWorld != null && pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list == null) return null;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor a = list[i];
                    if (a != null && a.data != null && a.data.id == pActorId) return a;
                }
            }
            catch { }
            return null;
        }

        private static Font ResolveFont()
        {
            try
            {
                Text[] all = Resources.FindObjectsOfTypeAll<Text>();
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i] != null && all[i].font != null)
                        {
                            return all[i].font;
                        }
                    }
                }
            }
            catch { }
            try
            {
                Font os = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
                if (os != null)
                {
                    return os;
                }
            }
            catch { }
            try
            {
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch { }
            return null;
        }

        private static void EnsureUi()
        {
            if (_canvasGo != null && _panelGo != null && _text != null)
            {
                return;
            }
            try
            {
                Font font = ResolveFont();
                _canvasGo = new GameObject("XiuXianSectPanelCanvas");
                UnityEngine.Object.DontDestroyOnLoad(_canvasGo);
                Canvas canvas = _canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 9001;
                _canvasGo.AddComponent<GraphicRaycaster>();

                _panelGo = new GameObject("XiuXianSectPanel");
                _panelGo.transform.SetParent(_canvasGo.transform, false);
                RectTransform prt = _panelGo.AddComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 0.5f);
                prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = new Vector2(860f, 640f);
                prt.anchoredPosition = new Vector2(0f, 0f);

                Image bg = _panelGo.AddComponent<Image>();
                bg.color = new Color(0.23f, 0.20f, 0.15f, 0.96f);
                bg.raycastTarget = true;
                Outline outline = _panelGo.AddComponent<Outline>();
                outline.effectColor = new Color(0.82f, 0.68f, 0.36f, 1f);
                outline.effectDistance = new Vector2(3f, -3f);

                Button closeBtn = _panelGo.AddComponent<Button>();
                closeBtn.targetGraphic = bg;
                closeBtn.transition = Selectable.Transition.None;
                closeBtn.onClick.AddListener(() =>
                {
                    try
                    {
                        if (_panelGo != null)
                        {
                            _panelGo.SetActive(false);
                            ModClass.LogInfo("[宗門面板] 已關閉");
                        }
                    }
                    catch { }
                });

                GameObject textGo = new GameObject("XiuXianSectPanelText");
                textGo.transform.SetParent(_panelGo.transform, false);
                RectTransform trt = textGo.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.offsetMin = new Vector2(32f, 24f);
                trt.offsetMax = new Vector2(-32f, -22f);

                Text text = textGo.AddComponent<Text>();
                text.font = font;
                text.fontSize = 22;
                text.lineSpacing = 1.12f;
                text.alignment = TextAnchor.UpperLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.supportRichText = true;
                text.color = new Color(1f, 0.94f, 0.78f, 1f);
                text.raycastTarget = false;

                _text = text;
                _panelGo.SetActive(false);
                ModClass.LogInfo("[宗門面板] UI 已建立（Canvas + 自繪面板，font=" + (font == null ? "null" : font.name) + "）");
            }
            catch (Exception e)
            {
                ModClass.LogError("[宗門面板] EnsureUi 例外：" + e);
            }
        }
    }
}