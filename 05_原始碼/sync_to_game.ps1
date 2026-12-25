# 將 05_原始碼/XiuXianMod 的執行期檔案「鏡像」同步到 WorldBox 的 Mods/XiuXianMod：
#   - 排除 bin/obj（NML 會執行期編譯 Mods\ 內所有 .cs，不能讓編譯產物進去）
#   - 目的地多出來的舊檔（原始碼已刪除／改名）會被清掉，避免 NML 編譯到殘留檔案
# 用法：
#   pwsh -File sync_to_game.ps1            # 只同步原始碼
#   pwsh -File sync_to_game.ps1 -Build     # 先 dotnet build 做編譯檢查，再同步
param(
    [string]$WorldBoxDir = "C:\Program Files (x86)\Steam\steamapps\common\WorldBox",
    [switch]$Build
)

$ErrorActionPreference = "Stop"
$src = Join-Path $PSScriptRoot "XiuXianMod"
$dst = Join-Path $WorldBoxDir "Mods\XiuXianMod"

if (-not (Test-Path -LiteralPath $src)) { throw "找不到原始碼資料夾：$src" }
if (-not (Test-Path -LiteralPath (Join-Path $WorldBoxDir "worldbox.exe"))) { throw "找不到 WorldBox：$WorldBoxDir（可用 -WorldBoxDir 指定）" }

if ($Build) {
    $dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
    $dotnet = if ($dotnetCmd) { $dotnetCmd.Source } else { "C:\Program Files\dotnet\dotnet.exe" }
    if (-not (Test-Path -LiteralPath $dotnet)) { throw "找不到 dotnet，請確認 .NET SDK 已安裝" }
    & $dotnet build (Join-Path $src "XiuXianMod.csproj") -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet build 失敗，中止同步" }
}

# 1) 複製：原始碼 -> 目的地（排除 bin/obj）
$srcFiles = Get-ChildItem -LiteralPath $src -Recurse -File | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
$srcRelSet = @{}
$copied = 0
foreach ($f in $srcFiles) {
    $rel = $f.FullName.Substring($src.Length).TrimStart('\')
    $srcRelSet[$rel] = $true
    $target = Join-Path $dst $rel
    New-Item -ItemType Directory -Force -Path (Split-Path $target -Parent) | Out-Null
    Copy-Item -LiteralPath $f.FullName -Destination $target -Force
    $copied++
}

# 2) 清理：刪掉目的地裡原始碼已不存在的舊檔（含殘留的 bin/obj）
$removed = 0
if (Test-Path -LiteralPath $dst) {
    Get-ChildItem -LiteralPath $dst -Recurse -File -Force | ForEach-Object {
        $rel = $_.FullName.Substring($dst.Length).TrimStart('\')
        if (-not $srcRelSet.ContainsKey($rel)) {
            Remove-Item -LiteralPath $_.FullName -Force
            $removed++
        }
    }
    # 3) 收掉清空後的空資料夾（由深到淺）
    Get-ChildItem -LiteralPath $dst -Recurse -Directory -Force | Sort-Object { $_.FullName.Length } -Descending | ForEach-Object {
        if (-not (Get-ChildItem -LiteralPath $_.FullName -Force | Select-Object -First 1)) {
            Remove-Item -LiteralPath $_.FullName -Force
        }
    }
}

Write-Output "已同步 $copied 個檔案 → $dst（清掉 $removed 個目的地多餘舊檔）"