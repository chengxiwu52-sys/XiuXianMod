# NML 骨架與神力按鈕（P0 實測筆記）

> 日期：2026-12-23（P0 初測 00:07；修正後複驗 00:41）　／　WorldBox **0.51.2**（Steam）　／　NeoModLoader **1.2.1**（DLL `FileVersion 1.2.1.0`、`ProductVersion 1.2.1+0d87dc7…`、`Company=WorldBoxOpenMods`；`Player.log` 的 Assembly 版本欄位為 `1.2.0.1`，NML 來源 commit `02266fe`）　／　狀態：**有效**

## 1. 模組怎麼被 NML 載入

- 遊戲本體：`C:\Program Files (x86)\Steam\steamapps\common\WorldBox\worldbox.exe`
- NML 位置：`worldbox_Data\StreamingAssets\mods\NeoModLoader_memload.dll`（外加 `NML\` 資料夾，內含 `Assembly-CSharp-Publicized.dll`、`Assemblies\`、`CompiledMods\`、`mod_compile_records.json`、`tab_order_records.json`）。
- 本機模組放：`<WorldBox>\Mods\<模組名>\`（本次：`Mods\XiuXianMod`）。
- **NML 會在執行期自己編譯 `Mods\<模組>\` 底下所有 `.cs`**，不是載入 `bin\Debug\*.dll`。所以：
  - `mod.json` 必須在模組資料夾根層；`BasicMod<ModClass>` 的入口類別放哪裡都能被找到（本次放 `Core/ModClass.cs`）。
  - **千萬不要把 `bin/`、`obj/` 複製進 `Mods\`**：`obj\...AssemblyInfo.cs` 等產物會被 NML 一起編譯，容易出現重複 AssemblyAttribute 之類的編譯錯誤。本專案的 `05_原始碼/sync_to_game.ps1` 已自動排除這兩個資料夾。
  - csproj 只是離線編譯檢查／IDE 開發用，NML 不讀它。
- NML **不支援熱重載（v1.0 起）**：改完程式碼 → 同步 → 重啟遊戲。
- 官方 `ModTemplate`（2026-12-23 `git clone`）給的目錄慣例：`ModClass.cs`、`mod.json`、`default_config.json`、`icon.png`、`Locales/`、`ModTemplate.csproj`。

### mod.json 本次內容（已實測可載入）

```json
{
    "name": "XiuXianMod",
    "author": "cheng",
    "version": "0.1.0",
    "description": "...",
    "iconPath": "icon.png",
    "Dependencies": [],
    "OptionalDependencies": [],
    "IncompatibleWith": []
}
```

- 模組 UID 由 NML 自動組出：`CHENG_XIUXIANMOD`（`mod_compile_records.json` 可看到）。作者名 `cheng` 是暫定，之後改 `mod.json` 即可。

### 本地化檔名（NML 慣例，不是 zh-CN/zh-TW/en）

| 檔名 | 語言 |
|---|---|
| `Locales/cz.json` | 簡體中文（**本機遊戲語言是簡中 → 實際載入這個**） |
| `Locales/ch.json` | 繁體中文 |
| `Locales/en.json` | 英文 |

> 計劃書裡寫的 `zh-CN/zh-TW/en` 是示意；實際請照上表命名，否則 NML `LocalizedTextManager` 不會載入。

## 2. 註冊 GodPower ＋ 自訂分頁按鈕（P0 可用片段）

```csharp
using System.Collections.Generic;
using NeoModLoader.General;          // SpriteTextureLoader
using NeoModLoader.General.UI.Tab;   // TabManager, PowersTabExtension, PowerButtonCreator

// 1) 先註冊 GodPower（必須在建立按鈕之前！）
GodPower power = new GodPower();
power.id = "xiuxian_test_power";
power.name = "xiuxian_test_power"; // 本地化 key 的基底
power.click_action = new PowerActionWithID(OnPowerClicked); // bool (WorldTile, string)
AssetManager.powers.add(power);

// 2) 建自訂分頁（5 個參數，第 5 個 pOptionDescKey 有預設值可省略）
PowersTab tab = TabManager.CreateTab(
    "XiuXian",                 // 分頁 ID → 實際物件名會變 Tab_XiuXian
    "tab_xiuxian",             // 標題 locale key
    "hotkey_tip_tab_other",    // 說明 locale key（P0 先借原版 key）
    SpriteTextureLoader.getSprite("ui/icons/iconSteam"));

// 3) 分組 → 加按鈕 → 更新版面
tab.SetLayout(new List<string> { "test" });
PowerButton btn = PowerButtonCreator.CreateGodPowerButton(
    "xiuxian_test_power",
    SpriteTextureLoader.getSprite("ui/icons/iconAttack"));
tab.AddPowerButton("test", btn);
tab.UpdateLayout();
```

- `GodPower.name` 用來組本地化 key：標題 key = `xiuxian_test_power`，說明 key = `xiuxian_test_power_description`（兩者都放在 `Locales/*.json`，值直接是文字；**不要**另建帶空格的變體 key）。
- 實測：`PowerActionWithID` 簽章是 `bool (WorldTile pTile, string pPowerID)`；玩家要先點選神力按鈕（外框變黃、左側出現作用中神力圖示與 ✕），再在世界格子點一下，才會呼叫 `click_action`。`pTile.x` / `pTile.y` 可直接用。
- 分頁圖示 P0 借用原版 `ui/icons/iconSteam`、神力圖示借用 `ui/icons/iconAttack`；P5 再換自繪像素圖（BACKLOG B-19）。
- 程式碼裡的 id、key、路徑統一放在 `Data/Keys.cs`、`Core/XiuXianConfig.cs`；`TestPower.Register()` 成功回傳 `true`，分頁／按鈕建立失敗回傳 `false`（`ModClass.OnModLoad` 據此記成功或失敗日誌）。內部以 `_powerAdded`（GodPower 只 `AssetManager.powers.add` 一次）與 `_registered` 兩個旗標，確保失敗後重試不會重複註冊同名 power。

### 2.1 設定值：default_config.json 與後備值

`default_config.json`：

```json
{
    "Default": [
        { "Id": "TestMessage", "Type": "TEXT", "TextVal": "你好，修仙界！（P0 測試訊息・來自 default_config.json）" }
    ]
}
```

- 讀法（`Core/ModClass.cs` → `ResolveTestMessage()`）：`GetConfig()[Keys.ConfigSectionDefault][Keys.ConfigTestMessage].GetValue() as string`（即 `cfg["Default"]["TestMessage"]`）；`cfg` 為 null、取不到、空字串或丟例外 → 一律退回 `XiuXianConfig.FallbackTestMessage`（「你好，修仙界！（P0 測試訊息・後備值）」），只記 warning，**不讓模組載入失敗**。
- 後備值與 `default_config.json` 的預設值**刻意寫得不同**：看 log 「測試訊息（解析結果）：…」是「來自 default_config.json」還是「後備值」，就能一眼判斷 config 有沒有被讀到。
- 啟動時解析一次，存進 `ModClass.TestMessage`；點擊神力時 `TestPower.OnPowerClicked` 印出 `ModClass.TestMessage`。
- `default_config.json` 的 `"Default"`／`"TestMessage"` 同時也是 `Locales/*.json` 的兩條翻譯 key（設定畫面上顯示的欄位名）。

## 3. 踩坑紀錄

| 現象 | 原因 | 解法 |
|---|---|---|
| 編譯錯 `'Config' is an ambiguous reference`（或誤指到原版） | 原版 Assembly-CSharp 有全域 `Config` 類別；在 `XiuXianMod.Content.*` 命名空間裡只用 `using XiuXianMod.Core;` 時，全域型別優先於 using 匯入 | 自訂類別改名 **`XiuXianConfig`**（`Core/XiuXianConfig.cs`） |
| 改了程式碼、同步後遊戲內沒變 | NML 1.x 不做熱重載 | 重啟遊戲 |
| NML 執行期沒編譯到模組 / 出現在 `mod_compile_records.json` 卻沒跑 | 把 `bin/obj` 同步進 `Mods\` 造成編譯錯 | 只同步原始檔（`sync_to_game.ps1`） |
| 遊戲內按鈕圖示暫時是原版 Steam ／劍圖示 | P0 借用原版 sprite path | P5 換自繪 icon；或用 NML `ResourceType.Sprite` 載入自訂 png |
| 遊戲 log 出現 `Failed to compile mod 一米_中文名:` + `Code\Patches\*.cs … error CS0234/CS0246/CS0103` | 工作坊舊模組「全文明种族版中文名(修仙版)」與新版 NML API 不相容（`NeoModLoader.General.Event` 不存在、`WarStartHandler`／`WarStartListener` 找不到），**與本模組無關** | 不用管；或在遊戲模組列表停用它（BACKLOG B-21；它位於 Steam 工作坊目錄 `steamapps\workshop\content\1206560\3526417737`，不在 `Mods`；2026-12-23 01:11 啟動仍見同樣失敗） |
| 遊戲 log 出現 `Failed to construct listener instance of ...Listener+<>c`（NML 自身，P0 初測在 435–437 行有 3 筆；複驗那次沒出現） | NML 掃描事件監聽時的內部訊息，原因未明 | P0 不受影響；P1a spike ① 要掛事件前，先用最小範例確認 NML Listener–Handler 可用，不行改走 Harmony patch（見 `04_技術筆記/README.md` 待驗證清單） |
| 啟動後在世界載入階段卡很久（`Preloading windows (2/5)` 跑上百行） | WorldBox 視窗失焦時會降速；把視窗切到前景就恢復 | 測試時保持遊戲視窗在前景 |

## 4. 專案這一側怎麼建置／部署

- 原始碼（唯一正本）：`05_原始碼/XiuXianMod/`
- 建置檢查：`dotnet build 05_原始碼\XiuXianMod\XiuXianMod.csproj -c Release`
  - csproj 以 `$(WorldBoxDir)`（預設 `C:\Program Files (x86)\Steam\steamapps\common\WorldBox`）定位參考組件：`Assembly-CSharp-Publicized.dll`、`NeoModLoader_memload.dll`、`UnityEngine*.dll`；可加 `-p:WorldBoxDir="..."` 覆蓋。
- 同步到遊戲：`pwsh -File 05_原始碼\sync_to_game.ps1 -Build`（`-Build` 先跑 `dotnet build`；不加只複製檔案）
  - 只複製 `bin`/`obj` 以外的檔案 → `<WorldBox>\Mods\XiuXianMod\`。
  - **鏡像同步**：複製完會刪掉目的地「原始碼正本已不存在」的多餘檔案（含殘留 `bin/obj`），再由深到淺刪空資料夾；輸出「已同步 N 個檔案…（清掉 M 個目的地多餘舊檔）」。所以重新命名／刪除原始檔不用手動清 `Mods\`。
  - 找 dotnet：先 `Get-Command dotnet`，找不到才退回 `C:\Program Files\dotnet\dotnet.exe`。

## 5. 實測 log 證據（`%USERPROFILE%\AppData\LocalLow\mkarpenko\WorldBox\Player.log`）

修正後複驗（2026-12-23 00:41:03；共 768 行、47,908 bytes）：

```
550: 005: Load Resources From Mod XiuXianMod  = 0.0118
553: [NML]: [XiuXianMod]: OnLoad
554: [NML]: [XiuXianMod]: == XiuXianMod 載入開始 ==
555: [NML]: [XiuXianMod]: 宣告資訊：name=XiuXianMod version=0.1.0 uid=CHENG_XIUXIANMOD
556: [NML]: [XiuXianMod]: 測試訊息（解析結果）：你好，修仙界！（P0 測試訊息・來自 default_config.json）
557: [NML]: [XiuXianMod]: GodPower 已註冊：xiuxian_test_power
558: [NML]: [XiuXianMod]: 測試神力按鈕已加入分頁：XiuXian
559: [NML]: [XiuXianMod]: P0 初始化完成：測試神力按鈕已註冊（id=xiuxian_test_power）
560: [NML]: [XiuXianMod]: Loaded
563: 008: Init Mod XiuXianMod                 = 0.0281
564: 009: Post-Init Mod XiuXianMod            = 0.0047
...
768: [NML]: [XiuXianMod]: ★ P0 測試神力已觸發！你好，修仙界！（P0 測試訊息・來自 default_config.json） 位置=(128,121) 時間=2026-12-23 00:41:03
```

（P0 初測 00:07:31 的 log 為 773 行；當時第 556 行對應的是「測試訊息：你好，修仙界！（P0 測試訊息）」、觸發在第 773 行，訊息不帶 config 標記；修正後改印「解析結果」可區分 config／後備值。）

- 556 行出現「來自 default_config.json」→ config 讀取成功（不是後備值）。
- 768 行是點地圖 (128,121) 格後的觸發訊息，與 556 行同一字串。
- 關閉遊戲後 log 正常收尾（`[SQLITE] closing db` → `db closed` → `Input System … Shutdown`）。

## 6. 參考

- 官方教學（目錄）：https://worldboxopenmods.gitbook.io/mod-tutorial-zh
- 按鈕／分頁 API（ExampleMod 用法）：`TabManager.CreateTab` + `tab.SetLayout` + `tab.AddPowerButton` + `tab.UpdateLayout`
- `NeoModLoader.General.UI.Tab.PowersTabExtension` 提供 `SetLayout`、`AddPowerButton`、`UpdateLayout` 等擴充方法。