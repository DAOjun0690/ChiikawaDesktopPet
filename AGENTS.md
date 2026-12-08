# ChiikawaDesktopPet — AI 協作與架構不變量規範

本文件是所有 AI（Antigravity、Claude Code、Codex 等）在本專案開發與審查時的**單一真相來源**。修改任何程式碼前請先遵守以下界線與不變量。

---

## 1. Code Review 動手界線與停止條件（防止多 AI 來回翻修）

當使用者要求「review / 審查 / 檢查」程式碼時，必須嚴格遵守分級門檻：

- **允許直接修改（僅限真 bug）**：
  - 資料遺失或錯誤覆寫（例如鎖檔覆蓋 `settings.json` / `autosave_profile.json`）
  - 未處理例外／閃退／跨執行緒存取錯誤
  - 安全漏洞（例如讀取 UNC 網路路徑）
  - 明確的功能失效或狀態死鎖（例如喚醒後角色消失、Boss Key 被突破、Hook 洩漏）
- **禁止自行修改（僅整理清單回報，等使用者點頭再動手）**：
  - 風格偏好、語法簡化、刪除防禦性判斷
  - 跨檔案翻舊帳、重命名、搬移既有測試檔
  - 推翻本文件已定案的設計取捨（例如「啟動遇鎖檔整個 session 不寫回」不可私自改回合併邏輯）
- **停止條件**：單次 review 修完上述真 bug 且全套測試通過即結束，不連鎖擴散重構周邊程式碼。

---

## 2. 專案核心架構不變量（不可違反）

### 2.1 存檔與鎖檔安全（`SettingsManager` / `ProfileManager` / `App`）
- 讀取設定與自動存檔必須使用 `LoadWithStatus` / `LoadFromFileWithStatus`，明確區分 `LockedOrIoError`、`Corrupt`、`Empty`、`NotFound`。
- **鎖檔禁止覆寫**：啟動時若 `settings.json` 或 `autosave_profile.json` 為 `LockedOrIoError`，整個 session 禁止覆寫該檔案，且**不**在鎖檔狀態下產生 `.corrupt` 備份，改以系統匣提示使用者。
- **損壞先備份**：僅在 `Corrupt` 或啟動還原中途拋出例外時呼叫 `ProfileManager.BackupUnreadableFile`；既有非空 `.corrupt` 備份不可被 0-byte 空檔覆蓋，二次損壞改存時間戳 `.corrupt`。
- 重新勾選系統匣「自動存檔角色狀態」與 `ReplaceSceneWithProfile` 結束時，必須呼叫 `SaveAutoSaveProfile(force: true)`。

### 2.2 DPI 與多螢幕座標契約（`NativeMethods` / `ClickThroughManager` / `BongoWindow` / `CharacterWindow`）
- 本專案為 **System DPI Aware**（無 `PerMonitorV2` manifest）；`GetWindowRect`、`Screen.AllScreens` 與 WPF DIP（乘除 `GetDipScale()`）皆位於系統 DPI 虛擬化座標系。
- `WH_MOUSE_LL`（`MSLLHOOKSTRUCT.pt`）回傳**原始實體像素**：
  - 點擊穿透與右鍵選單命中一律透過 `NativeMethods.IsPhysicalPointInsideWindow`（以**本行程視窗** `hwnd` 呼叫 `PhysicalToLogicalPointForPerMonitorDPI`）。
  - Bongo 滑鼠追蹤一律使用 `NativeMethods.GetPhysicalVirtualScreenBounds()`（以 `EnumDisplaySettings` 計算實體解析度聯集並於 `DisplaySettingsChanged` 清快取），不可改回 `SystemInformation.VirtualScreen`。
- **禁止對外部行程視窗 `hwnd` 呼叫 `PhysicalToLogicalPointForPerMonitorDPI`**（該 API 會轉換至外部視窗自身的 DPI 感知座標系，遇 DPI-unaware 舊程式反而錯算，見 `eb26b69`）。
- 多螢幕邊界判斷（如 `IsWindowSqueezed`）不可寫死 `0` 作為螢幕頂部，必須取目標視窗所屬螢幕的 `WorkingArea.Top`（支援負 Y 上方副螢幕）。

### 2.3 視窗生命週期與跨狀態交集（Boss Key × 休眠 × 雙人互動 × 關機）
- `CharacterWindow` 與 `BongoWindow` 由 `App` 建立時一律設 `PreventUserClose = true` 攔截 `Alt+F4`；正常關閉須經由 `Shutdown()` / `ForceClose()`；`OnClosed` 必須停用所有計時器與全域鍵鼠 Hook。
- 狀態回復函式（`ExitInteractionState`、`CancelInteractionState`、`ResumeFromSystemSuspend`、`UnhideAllCharacters`）必須同時考慮 `_isShuttingDown`、`IsPetHidden`、`_isSystemSuspended`、`_isInteracting`、`IsLoaded` 的交集，確保：
  - 互動中進入休眠再喚醒時，角色會重新顯示；
  - 互動中按 Boss Key 或踢除角色時，`InteractionCoordinator.CancelActiveInteraction()` 能乾淨中止且不突破 Boss Key；
  - `UnhideAllCharacters` 須採單窗異常隔離，確保 Hook、互動掃描與置頂 Watchdog 必定恢復。
- `App.GetWindowIcon()` 必須維持 `[ThreadStatic]` 快取＋`BitmapCacheOption.OnLoad`，禁止改成跨執行緒共用 `BitmapFrame`（WPF `BitmapDecoder` 具執行緒親和性，會讓多 STA 測試崩潰）。
- 對話框圖片不得讀取 UNC 網路路徑（`\\server\share`）。
- 系統關機／登出存檔與編輯對話框保護統一交由 `ShutdownSessionCoordinator` 處理。

### 2.4 素材打包與動畫載入（`AssetPipeline` / `CharacterAssetPackage` / `SpriteLoader`）
- 所有角色 `.zip` 打包一律走 `AssetPacker`（Python 建置腳本須呼叫 `asset_common.pack_with_asset_pipeline`），禁止私自用 `zipfile` 繞過 256 色量化與去重。
- `frames.txt` 影格去重展開必須同時支援 `ZipCharacterAssetPackage` 與 `DirectoryCharacterAssetPackage`（`SpriteLoader.LoadFrames`），且兩者都必須**重用已 `Freeze()` 的 `BitmapSource`** 避免記憶體膨脹。
- 動畫影格索引僅掃描同層（`parts.Length == 3`），且打包時跳過來源目錄既有的 `frames.txt`。

---

## 3. 驗證與 Git 提交規範

- 任何程式碼修改完成後，必須確認完整方案建置零錯誤並執行全套測試：
  ```powershell
  dotnet build src/ChiikawaDesktopPet.sln --no-restore
  dotnet test src/ChiikawaDesktopPet.sln --no-build
  ```
- Commit message 採 Conventional Commits 英文前綴（`fix`/`feat`/`perf`/`refactor`/`test`/`docs`）＋繁體中文標題＋精簡條列內文（說明根因、測試結果與實測數據，並寫出被否決的替代方案）；訊息只署名作者本人，不附 `Co-Authored-By` 等 AI 共同作者行。
- 提交前確認 `git status` 乾淨，不可遺留 `*_wpftmp.csproj` 等編譯暫存檔。
