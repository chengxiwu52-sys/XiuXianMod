# 《世界盒子》修仙模組 美術專項計劃書

> 文件版本：**v1.6（定稿・已確認・六輪複審（M0 就緒）後）**　日期：2026-12-26
> 適用基準：v1.0.0 已上架版本（GitHub Release／Steam 工作坊 item 3863144532）
> 依據：主計劃書 v1.0 定稿 §4「美術與音效清單」、BACKLOG B-19／B-29、`02_審閱紀錄/09_美術專項計劃書複審意見.md`、`10_美術專項計劃書二輪複審意見.md`、`11_美術專項計劃書三輪複審意見.md`、`12_美術專項計劃書四輪複審意見.md`、`13_美術專項計劃書五輪複審意見.md`、`14_美術專項計劃書六輪複審意見.md`
> 目標版本：**v1.1.0「美術專項」（直接發佈：GitHub Release ＋ Steam 工作坊更新同一 item）**
> 說明：本文件為主計劃書的補充專項計劃，不修改已凍結的 `修仙Mod計劃書_v1.0_定稿.md` 原文；與主計劃書有出入處以本文件「§9 偏離登記」為準。
> 狀態：**已確認・可開工（自 M0 起依序執行）**

---

## 0. 決策紀錄與修訂摘要

### 0.1 使用者決策（2026-12-26）

| 編號 | 決策事項 | 使用者決策 | 落實位置 |
|---|---|---|---|
| D1 | 風格方向：WorldBox 原版粗像素卡通圖示風（深色描邊、左上高光） | **是**（同意）；畫布尺寸於三輪複審依原版實測（全部原版同類圖示 Sprite 為 28×28）定為 **28×28**，見 §0.4 H1；使用者再以 D4 定案 | §3.1、§3.3；M1 風格樣張照常產出存檔，但**不再阻塞**後續階段 |
| D2 | 面板方向 | **採用建議**：深棕木框＋金銅鉚釘＋暗羊皮紙底（9-slice 自製貼圖，與現有淺米色文字搭配） | §3.3 H、§9 |
| D3 | 版本與發佈 | **直接升 v1.1.0**，重建 zip、更新 GitHub Release 並更新 Steam 工作坊（同一 item 3863144532） | §2.1、§5、§6 M5、§7 A7／A9、§8 |
| D4 | 尺寸方針（2026-12-26 四輪複審前指示） | **尺寸向遊戲看齊**：圖示畫布 28×28 為最終定案（不再保留「改回 64×64」選項）；留白與色數亦依原版圖示實測校準（見 §0.5 J1） | §3.1、§5.3、§7 A1／A6、§10 |

> 執行順序（計畫預設）：依 M0 → M1 → M2 → M3 → M4 → M5 連續執行；因 D1／D2 已確認，M1 樣張僅作留檔與自檢，不設等待關卡。若執行中想調整方向，可隨時喊停。

### 0.2 v1.0 草案 → v1.1 定稿修訂摘要

| 編號 | 修訂內容 |
|---|---|
| E1 | 寫入使用者三項決策 D1–D3，狀態改「已確認・可開工」 |
| E2 | M1 由「唯一等待關卡」改為「留檔自檢節點」；M5／§5／§8 改為直接發佈 v1.1.0（GitHub Release＋工作坊） |
| E3 | `XiuXianConfig.cs` 接線說明更正：使用中的圖示常數為 15 個；`PanelIconPath`（L38）為無人引用的死常數，一併移除；新增 8 個常數（法器 3、狀態 2、面板 3）→ 共 23 個 |
| E4 | 規格統一：44 張圖示**一律 64×64 畫布**（取消「法器和境界可視主體調整」的模糊寫法，避免與驗收 A1 矛盾）；**（v1.3 經原版實測改為 28×28，見 §0.4 H1）** |
| E5 | 面板三張貼圖（外框、標題匾、分隔飾條）全部列為正式產出（原「可選」字樣移除），與驗收 A1「3 張」一致 |
| E6 | §4.3 風險表「14 張靈根」更正為「16 張靈根（15 張品階×五行＋雜靈根 1 張）」 |
| E7 | 驗收 A2 改以實際字面量 grep（原寫 `iconFire` 在原始碼中無此字面量）；A3 第③張截圖改稱「原版角色檢視視窗的 trait／狀態列」，符合實際顯示位置 |
| E8 | §7 新增 A9 發佈驗證；§8 補 GitHub Release／工作坊更新／git tag／發佈檢查清單／`_stage` 等產出物；補「素材體積預估 < 200 KB」 |

### 0.3 v1.1 → v1.2 二輪複審修訂摘要

| 編號 | 修訂內容 |
|---|---|
| G1 | 分隔飾條 `xxm_panel_divider` 用途改為**面板固定裝飾線**（標題匾下緣／面板底緣），不再寫「插在宗門總覽各宗門之間」——兩面板內容是單一 Text 字串，文字間插 Sprite 會動到版面邏輯，違反 §2.1-4 |
| G2 | 驗收 A6 明示「色數 ≤12、留白邊 2–4 px」僅套用 44 張圖示；面板貼圖只檢文字對比與 9-slice 無變形 |
| G3 | M0 增加「量測原版同類圖示（神力／分頁／trait／狀態／裝備）的實際像素與 UI 顯示方式（固定尺寸或等比縮放）」，避免 64×64 在 trait 列被原生 1:1 放大；若需改尺寸走計劃變更並記入實作筆記（**已於三輪複審實測完成，見 §0.4 H1：原版為 28×28，畫布定為 28×28**） |
| G4 | 風險表與 §10 補「GitHub 發佈（push／建立 Release）可能需要使用者配合認證」，不只列 Steam |
| G5 | `xxm_panel_header` 補四邊 border：左右 40、上下 16（Unity Sliced 需四邊，缺上下會被拉伸） |
| G6 | 驗收 A7 明確 `SHA256SUMS.txt` 保留 v1.0.0 條目並新增 v1.1.0 條目（同檔兩行） |
| G7 | §5.6 補發佈順序與失敗處理：本地驗收 → zip／SHA → git tag／Release → 工作坊，每步驗證後才進下一步；發佈後若發現致命問題以 v1.1.1 修補，不撤回 v1.0.0 |
| G8 | 二輪複審新增本機 NML 1.2.1 二進位核實（DLL 內含 `GameResources`、`sprites.json`、`.meta`、`NCMSSpritesSettings`、`SpriteLoadUtils`、`LoadResourceFromFolder` 等字面量／型別），§4.1 增加此證據；`ArtifactSystem.CopyItemFields` 已排除 `cached_sprite`，覆蓋 `path_icon` 不會殘留舊圖 |

### 0.4 v1.2 → v1.3 三輪複審修訂摘要

| 編號 | 修訂內容 |
|---|---|
| H1 | **圖示畫布規格由 64×64 改為 28×28**：三輪複審以 UnityPy 讀取本機 `worldbox_Data/resources.assets` 實測——`iconAttack`、`iconSteam`、`iconImmortal`、`iconFire`、`culture_trait_youth_reverence` 全部是 **28×28** Sprite（28×28、整數像素 Rect）；全遊戲 1,432 個 icon 級 Sprite 為 28×28，64×64 僅 8 個（如 `iconWhiteHole`）。28×28 與原版同一像素網格，任何原生顯示或放大都不會出現額外縮放模糊；細化為「主體 24×24、四周 2 px 透明邊、1 px 深色描邊、8–12 色」（**留白與色數於 v1.4 依原版實測再校準為 3–6 px、4–12 色，見 §0.5 J1**）。面板 9-slice 貼圖維持 192×192／256×64／128×8 不變 |
| H2 | 面板套圖實作細節補齊：套用 9-slice 貼圖時 `Image.color` 需設為白色（還原為不染色），並停用／移除原本的 `Outline` 金邊（否則會疊出雙重邊框）；退回 fallback 時才還原舊的深棕底色與 `Outline` |
| H3 | 新增時序風險：`PowerTab` 在 `OnModLoad` 當下就呼叫 `SpriteTextureLoader.getSprite(...)` 建分頁與 12 顆按鈕；若 NML 註冊 `GameResources` 的時機晚於模組載入，當下取圖會失敗。M0 必須驗證註冊時序，備援為 `ArtAssets` 直接讀 PNG（不依賴 NML 資源註冊表） |
| H4 | §5 製作流程改為「先高解析生成／繪製 → 像素化並最近鄰縮到 28×28 → 去背→檢色數→描邊→驗證四角透明」；§6 M1／M2／M3 gate、§7 A1／A6、§3.1／§3.4 的 64×64 與「32 px 縮圖」字樣全部同步為 28×28 |
| H5 | M0 gate 更新：原版尺寸量測已由 G3 完成，M0 保留確認「`OnModLoad` 時序」「28×28 在神力按鈕（放大顯示）與 trait 列的實際呈現」；A3 第③張截圖放寬為「至少各 1 個靈根／境界／狀態自訂圖示」 |

### 0.5 v1.3 → v1.4 四輪複審修訂摘要

| 編號 | 修訂內容 |
|---|---|
| J1 | 寫入 D4「尺寸向遊戲看齊」定案；並以 UnityPy 解出原版圖示 RGBA 實測校準規格：原版圖示**內容不填滿 28×28**，主體邊界框約 14–21 × 12–24 px、四周留白約 2–7 px（`iconAttack` 內容 15×15、`iconFire` 16×20、`iconHealth` 17×16、`iconKings` 14×20、`iconImmortal` 21×12、`culture_trait_youth_reverence` 21×24）→ 規格由「主體 24×24、留 2 px」校準為「**主體約 16–22 px 置中、四周留 3–6 px 透明邊**，不強求填滿」。色數實測原版為 3–13 色（多數 6–7 色）→ 規格由「8–12 色」校準為「**4–12 色，目標 6–10 色**」 |
| J2 | 正面核實：原版遊戲本身大量使用 9-slice（`resources.assets` 有 116 個帶 border 的 Sprite，如 `windowInnerSlicedRound` 87×31 border 5/6/5/6、`windowBigNoTitle` 216×265 border 99/111/111/126），自製 9-slice 面板與遊戲慣例一致；§4.1 補此證據 |
| J3 | 移除 v1.3 留下的「若想維持 64×64 可在 M1 前提出」半開狀態：D4 定案 28×28，不再作為可推翻項 |
| J4 | §3.1、§5.3、§7 A6、§9 色數與留白條文全同步；§10 已確認清單補第 4 點（尺寸向遊戲看齊） |

### 0.6 v1.4 → v1.5 五輪複審修訂摘要

| 編號 | 修訂內容 |
|---|---|
| K1 | **反編譯核實 NML 資源機制**（`ilspycmd` 反編譯 `NeoModLoader_memload.dll` 與 `NML/Assembly-CSharp-Publicized.dll`）：資源鍵＝相對 `GameResources` 的路徑、**必須帶子資料夾前綴**、不帶 `GameResources/` 前綴、可省 `.png`、大小寫不敏感（例 `Icons/xxm_tab_xiuxian`、`UI/xxm_panel_frame`）；`SpriteTextureLoader.getSprite(p)` 即 `Resources.Load<Sprite>(p)`，NML 以 Harmony postfix 查表命中。§4.1 由「猜路徑格式」改為已核實規則 |
| K2 | 反編譯 `SpriteLoadUtils.NCMSSpritesSettings` 取得 `sprites.json` 完整 schema，補上可直接使用的 JSON 範例；重點：**未寫 `PivotY` 時預設 0（底部置中）**，`Default` 必須顯式寫 `PivotX 0.5／PivotY 0.5`；`Specific[].Path` 只比對檔名（含副檔名）；9-slice border 由 `BorderL/R/T/B` 原生產生；NML 自製 sprite 濾鏡為 `FilterMode.Point`（硬邊像素） |
| K3 | **時序風險（H3）關閉**：`WorldBoxMod` 反向核實——同一「Compile Mods And Load resources」任務內，逐模組 `Load Resources From Mod X` 排在 `Load Mods`（`TryInitMod`／`PostInitMod`＝`OnModLoad`）之前，故 `OnModLoad` 當下自訂 sprite 已可取得；風險列標記關閉，備援保留 |
| K4 | 新增風險列「資源鍵寫錯或缺子資料夾前綴 → `SpriteTextureLoader._cached_sprites` 把 null 永久快取（直到重開遊戲）」；對策：資源鍵集中 `XiuXianConfig` 常數、`ArtAssets.Get` 拿到 null 即改走檔案備援而非再問 `getSprite` |
| K5 | M0 內容收斂（路徑格式／時序已靜態核實，只剩 `path_icon` 類別與實機呈現）；§4.2、§5.4、§6 M0、§7 A1、§10 同步 |

### 0.7 v1.5 → v1.6 六輪複審（M0 就緒度）修訂摘要

**就緒判定：✅ 適合進入 M0。** 開工前 4 項核實全部通過（L1–L4），無阻擋項；M0 執行清單已補於 §6.1。

| 編號 | 核實項 | 結果 |
|---|---|---|
| L1 | 模組入口生命週期 | `Core/ModClass.cs` 繼承 `BasicMod<ModClass>`，`OnModLoad()` 在 NML「Load Mods」階段被呼叫，晚於「Load Resources From Mod」→ 與 §4.1 K3 時序一致，`OnModLoad` 當下可取自訂 sprite |
| L2 | 素材入包／入庫路徑 | `.gitignore` 只排除 `bin/`、`obj/`、`.vs/`、`06_發佈/_stage/`、實機日誌、`*.tmp` → `GameResources/**/*.png|json` 會正常入庫；`XiuXianMod.csproj` 只以預設規則編譯 `.cs`，不影響 PNG／JSON 隨資料夾鏡像與打包；`sync_to_game.ps1` 已核對會整夾鏡像（§3.4） |
| L3 | 待驗項數量 | 五輪反編譯後只剩 1 項真未知（`path_icon` 四類是否經 `SpriteTextureLoader`）＋1 項視覺確認，且皆有 §4.3 退路 → 正好由 M0 六類別抽測覆蓋 |
| L4 | 文件一致性（v1.5 全文掃描） | 無「無原始碼可讀／先 spike／時序確認」等過時字句殘留；版本、依據、M0 gate、A1 已同步 §4.1 範例；`sprites.json`、資源鍵格式、border 數值在 §3.3 H／§4.1／§5.4／§7 A1 四處一致 |
| （備註） | git 現況 | 目前有 6 個未追蹤文件（本計劃書 v1.5 前身＋09–13 五份複審意見）。M0 開工時可先 `docs:` commit 一次（建議），或留到 M5 依 A7 一併提交；不影響 M0 技術驗證 |

---

## 1. 背景與現況

v1.0.0 發佈時，功能、平衡、在地化與上架均已完成，但 P5 的美術工作只完成了**模組圖示 `icon.png`** 與三張截圖；遊戲內所有圖示仍是 P0 起借用的原版佔位圖，面板也是純色 Canvas。實機截圖 `06_發佈/實機截圖/01_修仙神力分頁_year101.png` 可直接看到：分頁是原版 Steam 圖示，12 顆神力按鈕全是同一把原版劍。

### 1.1 佔位現況盤點（原始碼證據）

| # | 位置 | 數量 | 目前使用的原版佔位 | 原始碼 |
|---|---|---|---|---|
| 1 | 底部「修仙」分頁圖示 | 1 | `ui/icons/iconSteam` | `Core/XiuXianConfig.cs` L21 `TabIconPath`；`Content/Powers/PowerTab.cs` L37 |
| 2 | 神力按鈕 | 12 | **全部** `ui/icons/iconAttack`（同一把劍） | `XiuXianConfig.cs` L24、33–35、149、201–202、264–266、313–314 |
| 3 | 靈根 trait（天／真／異 × 五行＋雜） | 16 | **全部** 同一個原版「不朽」trait 圖示 | `Content/Traits/TraitRegistry.cs` L44、104–132、142 |
| 4 | 境界 trait（練氣～大乘 8 階） | 8 | 同上（同一個「不朽」圖示） | `TraitRegistry.cs` L53–62、142 |
| 5 | 狀態：渡劫、走火入魔 | 2 | 全部借用原版 `burning`（火焰圖示） | `Content/StatusEffects/StatusRegistry.cs` L36–39、65、82–110 |
| 6 | 修仙文化特質 | 1 | `ui/Icons/culture_traits/culture_trait_youth_reverence` | `XiuXianConfig.cs` L309；`Systems/SectSystem.cs` L172 |
| 7 | 世界年表「突破」事件 | 1 | `ui/Icons/actor_traits/iconImmortal` | `XiuXianConfig.cs` L146；`Systems/ChronicleSystem.cs` L102 |
| 8 | 法器：飛劍、護身玉符、儲物袋 | 3 | 反射複製原版同型裝備模板（含圖示） | `Items/ArtifactSystem.cs` L17、95–142、171+ |
| 9 | 修士面板（760×520）／宗門面板（860×640） | 2 個面板 | 自建 Canvas：深棕純色底 `(0.23,0.20,0.15)`＋3px 金邊 `Outline`＋純文字，無任何貼圖 | `Content/UI/CultivatorPanel.cs` L317–323；`Content/UI/SectPanel.cs` L241–249 |

合計 **44 個遊戲內圖示佔位** ＋ **2 個面板無美術材質**。

另外兩個長期未關閉的 BACKLOG 條目即為此專項：

- **B-19**（2026-12-23）「替換 P0 暫用圖示」— 當時註明「美術留到 P5」，P5 未做，至今開啟。
- **B-29**（2026-12-24）「修士面板美術／原版風格化」— 自建 Canvas 簡樸深棕底，待正式美術。

---

## 2. 目標與範圍

### 2.1 目標

1. **44 個遊戲內圖示全部換成自製像素圖示**，不再有「同名同圖」或借用原版佔位圖的情況。
2. **兩個自建面板換上正式外框美術**（9-slice 深棕木框＋暗羊皮紙底），文字可讀性不低於現狀。
3. 所有素材**自製或生成式工具原創**、透明底 PNG、隨模組以 MIT 一同釋出，不搬用原版以外的第三方素材。
4. 不改動任何玩法、數值、存檔格式、本地化 key 與版面邏輯；美術載入失敗時**自動退回現有佔位圖**，零功能風險。
5. 完成後**直接升 v1.1.0 並發佈**：重建 zip 與 SHA256、GitHub Release v1.1.0、Steam 工作坊同一 item 更新（D3）。

### 2.2 範圍內（In Scope）

- 分頁圖示 1、神力圖示 12、靈根 trait 圖示 16、境界 trait 圖示 8、狀態圖示 2、文化特質圖示 1、年表事件圖示 1、法器圖示 3（合計 44）。
- 面板材質：共用 9-slice 外框、標題匾、分隔飾條（3 張）。
- 素材總覽預覽圖、風格樣張（留檔）、素材清單，以及文件／版本／發佈更新。

### 2.3 範圍外（Out of Scope，不做）

| 項目 | 原因 |
|---|---|
| 音效、粒子特效（天劫雷電等） | 主計劃書 §4 原則：全部借用原版 |
| 新地形 tile、新生物、新建築、單位外觀皮膚 | 主計劃書 §1.5 非目標；列 BACKLOG B-09／B-14 |
| 法器 3D 模型／投射物貼圖 | 續用原版投射物，法器只需物品圖示 |
| 玩法 UI 版面重排、新分頁、新按鈕 | 超出美術專項；若要改走一般變更流程 |
| 商店頁宣傳影片 | 非必要，另議 |

---

## 3. 美術規範（Style Guide）

### 3.1 整體方向（D1 已確認）

- **風格**：WorldBox 原版圖示的「粗像素卡通圖示風」——低解析度、粗描邊、大色塊、單一高光，放在深橄欖綠工具列與羊皮紙底上都能一眼辨識。
- **規格**：所有 44 張圖示**畫布一律 28×28 px、RGBA 透明底 PNG**（與原版同類 Sprite 同尺寸同網格）；主體置中約 16–22 px，四周留 **3–6 px 透明邊**（依原版實測：原版圖示內容邊界框 14–21 × 12–24 px、留白 2–7 px，不強求填滿）；主體造型可依題材調整，畫布尺寸不變。
- **描邊**：1 px 深色外輪廓（`#241A14` 或同色系深 60%），28×28 下仍維持剪影清楚。
- **色數**：每張 **4–12 色、目標 6–10 色**（含描邊與高光；原版實測 3–13 色、多數 6–7 色）；見 §9 偏離登記（主計劃書原寫 2–4 色階，實測在小尺寸下辨識度不足，放寬）。
- **光影**：左上 45° 主光，右下略暗；不做寫實漸層、不做網點、不做抗鋸齒糊邊。
- **文字**：圖示內**不放任何文字**（避免繁簡英問題）。

### 3.2 色彩語言

| 用途 | 配色 | 說明 |
|---|---|---|
| 金系 | 白銀底 `#E8E4D8` ＋ 金銅高光 `#F2C94C` | 刀劍、金氣、庚金 |
| 木系 | 翠綠 `#4CAF50`／深綠 `#2E7D32` | 嫩芽、藤蔓、青木 |
| 水系 | 湛藍 `#3FA9F5`／深藍 `#1565C0` | 水珠、浪花、玄水 |
| 火系 | 赤橙 `#FF6B35`／深紅 `#C62828` | 火焰、丹火、離火 |
| 土系 | 土黃 `#C49A52`／棕 `#7A5A2E` | 山石、厚土 |
| 品階・天 | 金白光環＋白金光暈 | 最尊貴，明顯發光 |
| 品階・真 | 紫氣 `#9C6ADE` | 次之 |
| 品階・異 | 青碧 `#3DB8A8` | 兩系交融感 |
| 品階・雜 | 灰褐 `#8A7F6A`，無光環 | 最樸素 |
| 修仙主色 | 仙青 `#6FE7DD`、丹金 `#F2C94C`、墨黑 | 分頁、宗門、年表、面板標題 |
| 雷劫 | 雷紫白 `#EDE7FF`＋暗紫雲 `#3B2A5A` | 天劫專用，與火系區隔 |

### 3.3 圖示清單與設計概念

#### A. 分頁（1）

| 檔名 | 用途 | 設計概念 |
|---|---|---|
| `xxm_tab_xiuxian` | 底部「修仙」分頁 | 太極八卦盤＋一縷上升仙氣（仙青／丹金），遠看即知是修仙分頁，不用原版 Steam 圖示 |

#### B. 神力按鈕（12，全部同尺寸同粗細，配合現有單一分組網格排列）

| 檔名 | 神力 | 設計概念 |
|---|---|---|
| `xxm_power_inspect` | 查看修士 | 八卦銅鏡／慧眼，鏡中映出小人打坐 |
| `xxm_power_grant_root` | 賜予靈根 | 張開的手掌＋五色靈光幼苗 |
| `xxm_power_qi_infuse` | 靈脈灌注 | 地脈泉眼＋向下傾注的仙青靈雨 |
| `xxm_power_qi_tide` | 靈氣潮汐 | 陰陽太極＋翻湧靈浪／月色潮汐 |
| `xxm_power_tribulation` | 降下天劫 | 烏雲＋三道紫白落雷 |
| `xxm_power_grant_pill` | 賜丹 | 葫蘆玉瓶＋一顆發光丹丸 |
| `xxm_power_grant_artifact` | 賜法器 | 飛劍裹仙光＋寶匣 |
| `xxm_power_grant_destiny` | 仙緣 | 紅線星辰／仙鶴啣光（命運星盤） |
| `xxm_power_view_sect` | 查看宗門 | 山門牌坊＋宗門令旗 |
| `xxm_power_fast_forward` | 開發快進（dev） | 沙漏＋疾風仙梭 |
| `xxm_power_dev_advance` | 測試推進（dev） | 丹爐＋向上氣旋箭頭 |
| `xxm_power_test` | 測試神力（dev） | 卷軸＋問號靈符（一眼可辨為測試用途） |

> 註：三顆 dev 測試神力目前與正式神力一同註冊在同一分組，仍給予專屬圖示，但構圖帶有沙漏、卷軸等「工具感」元素以區別。

#### C. 靈根 trait（16）＝ 五行 glyph × 品階處理

- 五行 glyph（5 張母版）：金＝劍/金氣旋、木＝靈芽、水＝水珠浪、火＝焰、土＝山石印。
- 品階處理（以同一母版變化，不是重畫）：

| 品階 | 邊框／光環 | 檔名 |
|---|---|---|
| 天靈根（×5） | 金白光環＋星芒 | `xxm_root_heaven_{metal,wood,water,fire,earth}` |
| 真靈根（×5） | 紫氣外圈 | `xxm_root_true_{metal,wood,water,fire,earth}` |
| 異靈根（×5） | 青碧雙弧光 | `xxm_root_dual_{metal,wood,water,fire,earth}` |
| 雜靈根（×1） | 五色混雜小點、無光環 | `xxm_root_mixed` |

#### D. 境界 trait（8，由低到高一眼可排序）

| 檔名 | 境界 | 設計概念 |
|---|---|---|
| `xxm_realm_qi` | 練氣 | 一縷青白氣旋 |
| `xxm_realm_foundation` | 築基 | 青石道基＋穩固台座 |
| `xxm_realm_golden_core` | 金丹 | 丹田中一顆金色丹珠 |
| `xxm_realm_nascent_soul` | 元嬰 | 光暈中打坐的小嬰／元神 |
| `xxm_realm_spirit` | 化神 | 眉心第三眼＋神識波紋 |
| `xxm_realm_void` | 煉虛 | 虛空裂縫＋星塵 |
| `xxm_realm_body` | 合體 | 陰陽合一／人與法相重疊剪影 |
| `xxm_realm_dacheng` | 大乘 | 蓮台＋圓滿光輪（備註：渡劫狀態另用雷雲） |

#### E. 狀態（2）

| 檔名 | 狀態 | 設計概念 |
|---|---|---|
| `xxm_status_tribulation` | 渡劫 | 烏雲落雷印記（與「降下天劫」神力同色系但不同構圖） |
| `xxm_status_qi_deviation` | 走火入魔 | 心火倒捲／紫黑魔焰＋失衡靈氣 |

#### F. 文化、年表（各 1）

| 檔名 | 用途 | 設計概念 |
|---|---|---|
| `xxm_culture_xiuxian` | 修仙文化特質 | 山門＋太極雲紋 |
| `xxm_log_breakthrough` | 年表「突破」事件 | 破境金光／一躍而上的仙階光芒 |

#### G. 法器（3）

| 檔名 | 法器 | 設計概念 |
|---|---|---|
| `xxm_artifact_flying_sword` | 飛劍 | 仙青劍身＋金柄＋拖尾靈光（與原版劍區隔） |
| `xxm_artifact_jade_charm` | 護身玉符 | 青白玉牌＋護體符紋 |
| `xxm_artifact_storage_bag` | 儲物袋 | 乾坤袋（棕布束口＋靈光紋） |

#### H. 面板材質（9-slice，共用一套，D2 已確認）

| 檔名 | 尺寸 | 內容 |
|---|---|---|
| `xxm_panel_frame` | 192×192，四邊 border 48 | 深棕木質外框＋金銅鉚釘邊＋內層暗羊皮紙底（中心平鋪拉伸） |
| `xxm_panel_header` | 256×64，9-slice（左右 border 40、上下 border 16） | 標題橫匾／捲軸頭，置於面板頂部作為標題底 |
| `xxm_panel_divider` | 128×8 | 金線分隔飾條，作為**面板固定裝飾**：標題匾下緣（或面板底緣）一條橫向金線；不改動面板內文字內容與「────────────」文字分隔線 |

- 文字仍使用現有淺米色 `(1, 0.94, 0.78)`；面板底色不得亮到使文字對比低於 4.5:1。
- 面板尺寸不變（修士 760×520、宗門 860×640）；只把 `Image` 由純色改為 `Sliced` 貼圖並保留原本的純色備援。標題匾與文字起始位置若重疊，僅微調文字內距，不改動面板尺寸與文字內容。
- **套圖細節**：套用 9-slice 貼圖時 `Image.color` 設為白色 `Color.white`（不染色），並停用／移除原本的 `Outline` 金邊（避免疊出雙重邊框）；sprite 取不到而走 fallback 時才還原深棕底色與 `Outline`。
- 分隔飾條只做固定裝飾，不嘗試插入文字行之間（兩面板內容皆為單一 `Text` 字串，`SectPanel` 以 `"────────────"` 文字行分隔，插入 Sprite 需改版面邏輯，超出範圍）。

### 3.4 命名與目錄

```
05_原始碼/XiuXianMod/
└── GameResources/                 ← 新增（NML 會自動載入此資料夾的 png 為 Sprite）
    ├── sprites.json               ← Default 必須顯式寫 PivotX 0.5／PivotY 0.5；UI 貼圖以 Specific 設 border（見 §4.1）
    ├── Icons/                     ← 44 張 28×28 圖示（xxm_*.png，見上表）
    └── UI/                        ← 面板 9-slice 貼圖 3 張
```

- 全部檔名小寫、`xxm_` 前綴（沿用模組既有 id 前綴，避免與原版／其他模組撞名）。
- `sync_to_game.ps1` 已核對（五輪複審）：只排除 `bin`／`obj` 路徑，其餘檔案全數鏡像到 `Mods\XiuXianMod` 並清除目的地多餘舊檔 → 新 `GameResources/` 會自動帶到，**不需修改**。
- 素材體積預估：44 張 28×28 小圖示各約 1–2 KB、3 張面板貼圖合計約 20–60 KB，整體新增 < 200 KB（對 v1.0.0 約 949 KB 的上傳包無影響）。

---

## 4. 技術方案

### 4.1 NML 自訂資源載入（已反編譯核實）

依 NML 官方文件：在模組資料夾下建 `GameResources`，`.png/.jpg` 會依 `sprites.json`（或 `.meta`）載入為 Unity `Sprite`，可用 `Resources.Load`／`SpriteTextureLoader.getSprite(...)` 取得。

- **本機版本核實（二輪複審，2026-12-26）**：靜態掃描本機 `worldbox_Data/StreamingAssets/mods/NeoModLoader_memload.dll`（NML 1.2.1），字串／中繼資料中確實存在 `GameResources`、`GameResourcesReplace`、`Resources`、`sprites.json`、`.meta`、`NCMSSpritesSettings`、`SpriteLoadUtils`、`LoadResourceFromFolder`、`Failed to load sprite from ` 等字面量與型別名 → 「`GameResources/` ＋ `sprites.json` 自動載入 Sprite」路線在本機版本有實作依據，非只憑網路文件。資源名稱格式與時序已於五輪複審反編譯核實（見下）；尚未確認的只剩各類 `path_icon` 是否經 `SpriteTextureLoader`。
- **9-slice 慣例核實（四輪複審，2026-12-26）**：`resources.assets` 中有 116 個帶 border 的 Sprite（如 `windowInnerSlicedRound` 87×31 border 5/6/5/6、`windowBigNoTitle` 216×265 border 99/111/111/126）→ 原版 UI 本身即用 9-slice `Image.Type.Sliced`，本計劃自製 9-slice 面板貼圖與遊戲慣例一致。

- **NML 載入與命名機制核實（五輪複審，2026-12-26，`ilspycmd 8.2.0.7535` 反編譯 `NeoModLoader_memload.dll` 與 `NML/Assembly-CSharp-Publicized.dll`）**：
  - **載入時序**（`NeoModLoader.WorldBoxMod`）：同一個「Compile Mods And Load resources」任務內，先編譯 → 逐模組排入 `Load Resources From Mod X`（`ResourcesPatch.LoadResourceFromFolder(<mod>/GameResources, Linker)`）→ 才執行 `Load Mods`（`loadMods` → `TryInitMod`／`PostInitMod`，即 `OnModLoad`）。**自訂資源在模組初始化前已載入**，`OnModLoad` 當下取圖可取得（H3 關閉）。
  - **資源鍵格式**（`ResourcesPatch.ResourceTree`）：`GameResources` 下的相對路徑，**必須帶子資料夾前綴**、**不帶 `GameResources/` 前綴**、可省略 `.png`、大小寫不敏感。例：`Icons/xxm_tab_xiuxian`、`UI/xxm_panel_frame`（若只寫檔名不帶資料夾，`tree.Get` 查不到）。
  - **取得路徑**：`SpriteTextureLoader.getSprite(path)` 實作即 `Resources.Load<Sprite>(path)`；NML 以 Harmony postfix 掛在 `Resources.Load`／`Resources.LoadAll` 上查表回傳自訂 sprite，不需修改遊戲端。
  - **快取 null 陷阱**：`SpriteTextureLoader._cached_sprites` 連查不到的 null 也會記住；路徑寫錯一次，該 key 直到重開遊戲都是 null。資源鍵全部集中在 `XiuXianConfig` 常數管理，M0 先驗證代表 key。
  - **`sprites.json` schema**（`SpriteLoadUtils.NCMSSpritesSettings`）：`{ "Default": {...}, "Specific": [ { "Path": "檔名含副檔名", ... } ] }`；可用欄位 `Alias`、`Path`、`PixelsPerUnit`、`PivotX`、`PivotY`、`BorderL`、`BorderR`、`BorderT`、`BorderB`、`RectX`、`RectY`、`RectW`、`RectH`。**未寫 `PivotY` 時預設 0（底部置中）**，不是 0.5 → `Default` 必須顯式寫 `"PivotX": 0.5, "PivotY": 0.5, "PixelsPerUnit": 1`。`Specific[].Path` 只比對檔名（含副檔名，不分目錄），故檔名全部加 `xxm_` 前綴避免與他模組撞名。
  - **濾鏡**：NML 自製 sprite 固定 `FilterMode.Point`（硬邊像素），28×28 像素圖不會被雙線性糊掉。
  - **9-slice border**：`BorderL/R/T/B` 直接傳入 `Sprite.Create(..., border)` 成為 `sprite.border`，`Image.Type.Sliced` 直接可用，不需要 fallback 自建 border。
  - **建議 `sprites.json`**：

    ```json
    {
      "Default": { "PixelsPerUnit": 1, "PivotX": 0.5, "PivotY": 0.5, "BorderL": 0, "BorderR": 0, "BorderT": 0, "BorderB": 0 },
      "Specific": [
        { "Path": "xxm_panel_frame.png",   "PixelsPerUnit": 1, "PivotX": 0.5, "PivotY": 0.5, "BorderL": 48, "BorderR": 48, "BorderT": 48, "BorderB": 48 },
        { "Path": "xxm_panel_header.png",  "PixelsPerUnit": 1, "PivotX": 0.5, "PivotY": 0.5, "BorderL": 40, "BorderR": 40, "BorderT": 16, "BorderB": 16 },
        { "Path": "xxm_panel_divider.png", "PixelsPerUnit": 1, "PivotX": 0.5, "PivotY": 0.5, "BorderL": 8,  "BorderR": 8,  "BorderT": 0,  "BorderB": 0 }
      ]
    }
    ```

    （分隔飾條給左右 border 8，橫向拉伸時兩端金線端點不變形。）
- **M0 仍需實機確認的兩件事**：① 依上述格式放 1 張測試圖，確認 `Icons/...` 鍵在 `OnModLoad` 當下真的取到 sprite 且 28×28 在神力按鈕／trait 列呈現正常；② 各類 `path_icon`（trait／status／年表／法器）是否經 `SpriteTextureLoader` 吃到自訂 sprite。
- **備援方案（若 `SpriteTextureLoader.getSprite` 取不到自訂圖）**：自寫 `Core/ArtAssets.cs`，用 `Texture2D.LoadImage(File.ReadAllBytes(...))` 讀模組資料夾內的 PNG（資料夾路徑由模組組件位置或 `ModClass` 的宣告資料夾取得）→ `Sprite.Create(...)`，成功後快取；9-slice 則另以 `Sprite.Create(tex, rect, pivot, 1f, 0, SpriteMeshType.FullRect, border)` 建出帶 border 的 sprite。
- **統一入口** `Core/ArtAssets.cs`：`Sprite Get(string pKey, string pFallbackVanillaPath)`——先試自訂 sprite，失敗則記一次警告並回傳原版佔位；提供 `PathIcon(string pKey, string pFallback)` 給 `path_icon` 欄位使用。資源鍵常數形如 `"Icons/xxm_power_inspect"`、`"UI/xxm_panel_frame"`（不帶 `GameResources/` 前綴）。

### 4.2 各接線點修改

| 檔案 | 修改 |
|---|---|
| `Core/XiuXianConfig.cs` | 15 個**使用中**的圖示常數（12 神力＋分頁＋年表＋文化特質）改指向自訂資源名；新增 8 個常數（法器 3、狀態 2、面板 3）→ 共 23 個；值採 §4.1 鍵格式（`Icons/xxm_*`、`UI/xxm_*`，不帶 `GameResources/` 前綴）；**移除無人引用的死常數 `PanelIconPath`（L38）** |
| `Content/Powers/PowerTab.cs` | 分頁與按鈕取圖改走 `ArtAssets.Get(path, fallback)` |
| `Content/Traits/TraitRegistry.cs` | 廢除單一 `_placeholderIcon`；改 `RootTable`／`RealmTable` 遍歷時依 id 對應各自圖示（`IconForTraitId(id)`），找不到才落回原版不朽圖示 |
| `Content/StatusEffects/StatusRegistry.cs` | 渡劫／走火入魔各自指定自訂圖示；`FindVanillaStatusIcon` 僅留作 fallback |
| `Systems/SectSystem.cs`（文化特質） | `CultureCultivationIconPath` 改自訂 |
| `Systems/ChronicleSystem.cs` | 年表 `path_icon` 改自訂 |
| `Items/ArtifactSystem.cs` | `CopyItemFields` 之後把 3 件法器各自 `path_icon` 蓋成自訂圖示（複製模板時不覆蓋） |
| `Content/UI/CultivatorPanel.cs`、`SectPanel.cs` | `Image` 改掛 `xxm_panel_frame`（`Image.Type.Sliced`、`Image.color = Color.white`、停用 `Outline`）＋標題列掛 `xxm_panel_header`＋標題匾下緣加一條 `xxm_panel_divider` 固定裝飾；文字內容與版面邏輯不變；載入失敗或 `sprite == null` 時維持現有深棕純色＋Outline，行為不變 |
| `sync_to_game.ps1` | 不需改（M0 驗證會帶上新 `GameResources`） |

### 4.3 風險清單

| 風險 | 機率 | 影響 | 對策 |
|---|---|---|---|
| NML 自訂 sprite 路徑格式與文件不同（1.2.1 memload 版） | — | — | **已關閉（§0.6 K1）**：反編譯 `WorldBoxMod`／`ResourcesPatch` 確認鍵格式為 `Icons/...`、`UI/...` 相對路徑（不帶 `GameResources/`）；M0 仍做一次實機確認 |
| trait／status／裝備的 `path_icon` 不經 `SpriteTextureLoader`，而是吃原版 Resources atlas | 中 | 該類圖示不顯示 | M0 每個類別各測 1 張（分頁、神力、trait、status、年表、法器）；若該類不吃自訂 sprite，退路是保留原版對應圖示、其餘照換，並在計劃中記錄 |
| 面板貼圖在 Unity `Image` 上拉伸失真／文字對比不足 | 低 | 觀感 | 9-slice border 實測預覽；文字區另加半透明深色底板（必要時） |
| 小尺寸（28×28）辨識度差 | 中 | 觀感 | 28×28 即原版同格，先做 28×28 母版自檢（放大 4×目視），粗描邊＋大色塊、單一主體；**16 張靈根**（15 張品階×五行＋雜靈根 1 張）靠 glyph＋光環雙重編碼 |
| ~~`PowerTab` 在 `OnModLoad` 當下就取 sprites：若 NML 註冊 `GameResources` 的時機晚於模組載入，當下取圖為 null~~ | — | — | **已關閉（§0.6 K3）**：反編譯確認 `Load Resources From Mod` 排在 `Load Mods`（`OnModLoad`）之前；備援保留 |
| 資源鍵寫錯或缺子資料夾前綴 → `SpriteTextureLoader._cached_sprites` 把 null 永久快取（直到重開遊戲） | 低 | 該圖示空白 | 資源鍵集中 `XiuXianConfig` 常數；`ArtAssets.Get` 拿到 null 即改走檔案備援（不再用 `getSprite` 的同 key 快取）；M0 驗證代表 key |
| AI 生成圖風格不統一、有雜點／不是真透明底 | 中 | 觀感 | 統一提示詞模板＋統一色盤；統一腳本做去背／裁切／像素化／檢色數；人工逐張檢查 |
| 授權爭議 | 低 | 發佈 | 全部自製或生成式原創；更新 `LICENSE` 素材補充與新增素材清單 |
| 覆蓋到使用者既有素材 | 低 | 資料 | `GameResources/` 為新目錄；`icon.png` 沿用不動；先檢查 `Mods/XiuXianMod` 無同名殘留 |
| ~~原版 UI 若以原生像素 1:1 顯示圖示，64×64 在 trait／狀態列可能偏大或超出格子~~ | — | — | **已關閉（§0.4 H1）**：三輪複審實測原版同類 Sprite 全為 28×28，44 張圖示畫布統一改為 28×28，與原版同格 |
| GitHub 發佈（push／建立 Release）或 Steam 工作坊更新需要帳號認證 | 中 | 發佈 | 沿用 v1.0.0 已成功的推送／發佈方式；若憑證失效或需互動登入，請使用者接管；本地 zip／SHA／文件先完成，不影響本機可用版本 |

---

## 5. 製作流程

1. **樣張（留檔自檢，不阻塞）**：出 1 張分頁圖＋3 張神力圖（查看修士／賜予靈根／降下天劫）＋1 張面板框＋天靈根火／雜靈根各 1 張，拼成 `美術樣張_v1.png` 存檔並做縮圖自檢；因 D1／D2 已確認，直接續行 M2。
2. **批量產出**：以生成式圖像工具（固定風格提示詞：`pixel art game icon, chunky pixels, bold 1px dark outline, single centered silhouette, flat vivid colors, left-top highlight, transparent background, no text` ＋各圖設計概念）先出 512×512 高解析草圖，或程式化以母版變色生成靈根 16 張；再統一像素化到 28×28 網格。
3. **後處理**：去背→像素化（最近鄰縮到 28×28，必要時手動修格）→檢色數（4–12，目標 6–10）→補 1 px 深色描邊→驗證 alpha 與四角透明、主體置中留白 3–6 px→放大 4×（112×112）目視自檢；面板框另做 9-slice 拉伸預覽。
4. **整合**：寫入 `GameResources/` 與 `sprites.json`（用 §4.1 範例：Default 顯式 Pivot 0.5／0.5＋UI 三筆 Specific border）→ 改常數（`Icons/xxm_*`、`UI/xxm_*`）與各接線點 → `sync_to_game.ps1 -Build`。
5. **實機驗收**：啟動遊戲，按截圖清單逐項取證；有問題回到第 2 步重出該張。
6. **收尾與發佈（D3，固定順序，每步驗證後才進下一步）**：
   ① 本地驗收 A1–A8 全過 → ② 更新文件、版本號 v1.1.0、CHANGELOG、zip、SHA256（`SHA256SUMS.txt` 保留 v1.0.0 條目並新增 v1.1.0 條目）、素材總覽圖、截圖 → ③ git commit／tag `v1.1.0`／push → ④ 建立 GitHub Release `v1.1.0` 並驗證附件下載 SHA256 → ⑤ 以 NML 同一 item 更新 Steam 工作坊並驗證 `GetPublishedFileDetails`（A9）。
   - 任一步需要帳號登入／互動確認時，請使用者接管；認證失敗不影響前面已完成的本地版本。
   - 發佈後若發現致命問題：**不撤回 v1.0.0**（保留可用舊版），以 v1.1.1 修補並記錄於變更記錄。

---

## 6. 里程碑與工作量

以 AI 代理連續作業估算（非人日週數）：

| 階段 | 內容 | 預估 | 完成判準（Gate） |
|---|---|---|---|
| **M0 技術 spike** | 建 `GameResources/`＋`sprites.json`（§4.1 範例）；分頁先換 1 張測試圖；逐類別（分頁、神力、trait、status、年表、裝備）各測 1 張，驗證資源鍵命中、`OnModLoad` 取圖、28×28 在神力按鈕（放大）及 trait 列的呈現 | 0.5 天 | 6 個類別皆確認「可吃到自訂 sprite」或「有備援路徑」；Player.log 無例外 |
| **M1 風格樣張** | 6–8 張代表圖＋面板框預覽拼圖（留檔 + 自檢） | 0.5 天 | 樣張存檔、原生 28×28 與放大 4× 自檢可辨；**不設等待關卡**（D1／D2 已確認） |
| **M2 分頁＋神力** | 分頁 1＋神力 12 | 1 天 | 13 張入庫並在分頁截圖中全部可見、互不混淆 |
| **M3 靈根／境界／狀態／文化／年表** | 16＋8＋2＋1＋1＝28 張 | 1.5 天 | 28 張入庫；原版角色檢視視窗 trait／狀態列至少各見 1 個自訂靈根／境界／狀態圖示；原生 28×28 可辨識 |
| **M4 法器＋面板外框** | 法器 3 張＋面板 9-slice 3 張 | 1.5 天 | 兩面板換框後文字可讀、無破圖；法器圖示可顯示 |
| **M5 整合驗收與發佈** | 全套檢查、截圖、BUILD、zip／SHA、CHANGELOG／BACKLOG／TESTING／變更記錄／版本號、git tag、GitHub Release、工作坊更新 | 1 天 | §7 驗收全過；v1.1.0 已發佈（GitHub Release 可下載、工作坊 item 已更新） |
| **合計** | 44 圖示＋3 面板貼圖 | **約 6 天** | |

### 6.1 M0 執行清單（開工即照做）

> 目的：用最少素材（測試用臨時圖即可，不必等正式美術）確認六類別都能吃到自訂 sprite；M0 **不產出**正式 44 張圖。

1. **建骨架**：`05_原始碼/XiuXianMod/GameResources/` 下建 `sprites.json`（照 §4.1 範例）與 `Icons/`、`UI/`；放 1 張 28×28 透明底測試圖（例 `Icons/xxm_tab_xiuxian.png`）與 1 張 9-slice 測試圖（`UI/xxm_panel_frame.png`，192×192）＋ `UI/xxm_panel_header.png`、`UI/xxm_panel_divider.png`。
2. **寫入口**：新增 `Core/ArtAssets.cs`（`Get`／`PathIcon`，先試 `SpriteTextureLoader.getSprite`，null 則直接讀 PNG 備援並記一次警告）；`XiuXianConfig` 先把 `TabIconPath` 改為 `"Icons/xxm_tab_xiuxian"`（其餘常數等 M2–M4 再換）。
3. **編譯同步**：`pwsh -File 05_原始碼/sync_to_game.ps1 -Build`（0 警告 0 錯誤）。
4. **啟動取證**：開 WorldBox → 看底部「修仙」分頁圖示是否變成測試圖；看 `03_專案管理/實機日誌/` 或 `Player.log` 有無 `XiuXianMod` 例外／missing sprite。
5. **六類別抽測**（每類只換 1 個、共 6 個，可同一輪做完）：
   - 分頁：`TabIconPath → Icons/xxm_tab_xiuxian`（步驟 2 已做）
   - 神力按鈕：先換 `PowerTestIconPath → Icons/xxm_power_test`（按鈕建立時取圖，驗時序）
   - trait：`TraitRegistry` 先只讓 `xxm_root_heaven_fire`、`xxm_realm_qi` 用自訂圖，其餘仍佔位
   - 狀態：`xxm_status_tribulation`
   - 年表：`LogBreakthroughIconPath → Icons/xxm_log_breakthrough`
   - 法器：`ArtifactSystem` 飛劍 `path_icon → Icons/xxm_artifact_flying_sword`
6. **順手驗 9-slice**：`CultivatorPanel` 背景先試掛 `UI/xxm_panel_frame`（`Image.color = Color.white`、停用 `Outline`），看拉伸不變形、文字可讀；不 OK 就記下問題、M4 再調（不阻擋 M0）。
7. **記錄**：把每類「路徑字串／是否命中／若未命中採哪條退路／截圖檔名」寫入 `04_技術筆記/美術專項實作筆記.md` M0 章節；更新 `03_專案管理/里程碑追蹤.md` M0 狀態。
8. **M0 通過判準**：六類別全部「命中自訂 sprite」或「已定備援（該類保留原版圖示）」；Player.log 0 個 `XiuXianMod` 例外；分頁截圖可見測試圖不糊。

---

## 7. 驗收標準

| # | 項目 | 可量測標準 |
|---|---|---|
| A1 | 素材完整性 | `GameResources/Icons/` 44 張 PNG，全部 **28×28** RGBA、四角透明、檔名與 §3.3 表一致；`GameResources/UI/` 3 張（外框、標題匾、分隔飾條）；`sprites.json` 可解析且含 `Default`（`PivotX`／`PivotY`＝0.5）與 3 筆 UI `Specific` border（外框 48、標題匾 40/16、飾條 8）；新增總體積 < 200 KB |
| A2 | 佔位清零 | `grep` 原始碼：`XiuXianConfig.cs` 不再出現字面量 `ui/icons/iconAttack`、`ui/icons/iconSteam`、`ui/Icons/actor_traits/iconImmortal`、`ui/Icons/culture_traits/culture_trait_youth_reverence`（fallback 常數／函式內允許保留）；`iconFire` 等原版動態取值僅存在於 fallback；`TraitRegistry` 不再 24 個 trait 共用一個圖示；`PanelIconPath` 已移除 |
| A3 | 實機取證 | 至少 4 張 1920×1038 截圖：① 修仙分頁全覽（分頁圖示＋12 顆神力圖示）② 修士面板新外框 ③ **原版角色檢視視窗**的 trait／狀態列至少各見 1 個自訂靈根／境界／狀態圖示 ④ 宗門面板新外框；另補 1 張年表事件（突破）或法器圖示截圖（若該類自訂圖可行） |
| A4 | 零回歸 | `sync_to_game.ps1 -Build` 0 警告 0 錯誤；啟動與操作後 Player.log 0 個 `XiuXianMod` 例外、0 個 missing sprite 錯誤；新舊存檔讀取正常（沿用既有存檔快測） |
| A5 | 退回安全 | 故意把一張自訂圖改名 → 該圖示退回原版佔位、功能正常、只記一次警告（測試後還原） |
| A6 | 美感量化 | **僅套用 44 張圖示**：畫布 28×28、每張色數 4–12（目標 6–10）、主體置中且四周留 3–6 px 透明邊（依原版實測校準）；原生 28×28 檢視與放大 4×（112×112）拼圖目視剪影可辨、無模糊。面板 3 張貼圖不檢色數，只檢：9-slice 拉伸無變形、與文字對比 ≥ 4.5:1 |
| A7 | 文件同步 | `BACKLOG.md` B-19／B-29 標 ✅ 完成；`變更記錄.md`、`03_專案管理/TESTING.md`（新增美術驗收節）、`里程碑追蹤.md`、`CHANGELOG.md` [1.1.0]、`README.md`、`mod.json` 版本 `1.1.0`、`LICENSE` 素材補充、`04_技術筆記/美術專項實作筆記.md`（新）與 `04_技術筆記/README.md` 索引、`06_發佈/發佈檢查清單.md`、`06_發佈/*` 截圖與 `_stage`、zip 全部更新；`SHA256SUMS.txt` **保留 v1.0.0 條目並新增 v1.1.0 條目**（同檔兩行）；`.gitignore` 不影響素材入庫 |
| A8 | 效能 | 圖示只在註冊時載入一次並快取，無新增每幀邏輯；不要求重跑 5000 人 A/B（若 A4 發現任何疑慮再補） |
| A9 | 發佈驗證（D3） | git commit＋tag `v1.1.0` 已推送；GitHub Release `v1.1.0` 已公開且附件 `XiuXianMod_v1.1.0.zip` 下載後 SHA256 與 `SHA256SUMS.txt` 一致；Steam 工作坊 item `3863144532` 已更新（`GetPublishedFileDetails` 回 `result=1`、`time_updated` 晚於 v1.0.0、`visibility=0`、`banned=0`、`file_size` 與新目錄相符）；版本號／變更說明已在頁面或 `mod.json` 呈現。若任一步因帳號認證需使用者接管，該步待接管完成後才判 PASS，其餘本地驗收（A1–A8）不受影響 |

---

## 8. 產出物清單

| 產出 | 位置 |
|---|---|
| 44 張圖示 PNG ＋ 3 張面板貼圖 ＋ `sprites.json` | `05_原始碼/XiuXianMod/GameResources/` |
| 美術總覽預覽圖（全部圖示拼圖，含原生 28×28 與放大 4× 對照） | `06_發佈/美術素材/美術素材總覽_v1.1.png`（新增目錄） |
| 風格樣張 | `06_發佈/美術素材/美術樣張_v1.png` |
| 素材清單（檔名／用途／設計概念／授權） | `06_發佈/美術素材/素材清單.md` |
| 原始碼修改 | `XiuXianConfig.cs`、`ArtAssets.cs`（新）、`PowerTab.cs`、`TraitRegistry.cs`、`StatusRegistry.cs`、`SectSystem.cs`、`ChronicleSystem.cs`、`ArtifactSystem.cs`、`CultivatorPanel.cs`、`SectPanel.cs` |
| 實機截圖（≥4 張） | `06_發佈/實機截圖/` |
| v1.1.0 zip＋SHA256 | `06_發佈/XiuXianMod_v1.1.0.zip`、`06_發佈/SHA256SUMS.txt`、`06_發佈/_stage/XiuXianMod/` |
| 技術筆記 | `04_技術筆記/美術專項實作筆記.md`（新） |
| 文件更新 | BACKLOG、變更記錄、TESTING、里程碑、CHANGELOG、README、mod.json、LICENSE、發佈檢查清單、工作坊說明（中／英，含新截圖與美術說明） |
| git | commit ＋ tag `v1.1.0` ＋ push `main` |
| GitHub Release | `v1.1.0`（附件 `XiuXianMod_v1.1.0.zip` 及 Release notes） |
| Steam 工作坊 | item `3863144532` 更新（同一 item，NML 上傳）；頁面說明／截圖補強（B-58）一併辦理 |

---

## 9. 偏離登記（相對主計劃書 v1.0）

| 主計劃書原文 | 本專項（已確認） | 理由 |
|---|---|---|
| §4「圖示 64×64 以內、2–4 色階像素風」 | 色數放寬為 4–12 色、目標 6–10 色（描邊與高光另計；原版實測 3–13 色）；尺寸依實測定為 28×28（與原版同格，仍在「以內」，D4 定案） | 2–4 色階無法表現五行與品階差異；原版同類 Sprite 實測為 28×28、3–13 色 |
| §4「UI 面板沿用原版 9-slice 羊皮紙/木框風格」 | 自製一套「深棕木框＋金銅鉚釘＋暗羊皮紙底」9-slice 貼圖（非原版素材） | 原版 prefab 不可用（B-29 已記 NRE 原因），自製風格化最接近且授權乾淨 |
| §4 GodPower 列 7 個 | 實作已擴充為 12 個神力按鈕（含開發快進、查看宗門、測試推進、測試神力等），全數給圖示 | 以實際程式為準；dev 三顆以工具感構圖區分 |
| §4 狀態列「約 6 種」 | 實作實際為 2 種狀態（渡劫、走火入魔） | 以實際程式為準 |

---

## 10. 已確認決策與殘留假設

**已確認（2026-12-26，見 §0.1）：**

1. 風格方向：採用「WorldBox 原版粗像素卡通圖示風（深色描邊、左上高光；畫布 28×28，依三輪複審實測原版同格，見 §0.4 H1）」（D1）。
2. 面板方向：採用「深棕木框＋金銅鉚釘＋暗羊皮紙底」（D2）。
3. 版本與發佈：直接升 v1.1.0，完成後重建 zip、更新 GitHub Release 與 Steam 工作坊（D3）。
4. 尺寸方針：**尺寸向遊戲看齊**——圖示畫布 28×28 為最終定案，留白 3–6 px、色數 4–12（目標 6–10）依原版實測校準（D4）。

**殘留假設（可直接推翻，不需重寫計劃書）：**

- 執行順序依 M0 → M5 連續進行；M1 樣張只留檔自檢、不停下等待。
- 上架時若 **GitHub（push／Release）或 Steam 工作坊**需要登入／人工確認，依實際情況請使用者接管；其餘步驟自動完成。
- 若 M0 實測發現某一類原版欄位吃不到自訂 sprite，該類保留原版對應圖示並在實作筆記與驗收表記錄，其餘照換（見 §4.3）。
- **已於三輪複審實測並改定（見 §0.4 H1）**：原版同類 Sprite 全為 28×28，44 張圖示統一 28×28；D4 定案。
- **NML 資源鍵格式、`sprites.json` schema 與載入時序已由五輪複審反編譯核實（§0.6 K1–K3）**：M0 只剩「`path_icon` 類別是否經 `SpriteTextureLoader`」與「28×28 實機呈現」兩項要確認。