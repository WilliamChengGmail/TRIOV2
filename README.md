# TRIOV2

TRIOV2 系統開發專案（WPF 主程式 + 特權服務 + 開發工具），目標裝置為 10.1 吋觸控面板（1920×1200）。

## 專案結構

| 資料夾 | 用途 |
|---|---|
| `src\` | 主程式原始碼：`TRIOV2.App`（WPF 介面）、`TRIOV2.Core`、`TRIOV2.Data`、`TRIOV2.PrivilegedService` |
| `src\Tools\` | 所有開發工具的**原始碼**（一個工具一個資料夾） |
| `Tools\` | 工具的**執行檔與啟動批次檔**（自包含發佈產物，免安裝 .NET） |
| `Database\` | 開發用 SQLite 資料庫（`system_config.db`、`system_event.db`、`main.db`、`data.db`、`config.db`） |
| `docs\` | 架構與設計文件、使用手冊 |
| `WorkLog\` | 工作紀錄 |
| `DocumentsAndInformation\` | 開發歷程文件 |

## 工具

- **啟動方式、批次檔對照、部署到隨身碟**：見 [`Tools/readme.md`](Tools/readme.md)
- **Tools 目錄樹狀結構**：見 [`file structure.md`](file%20structure.md)
- **一次發佈全部工具**：`src\Tools\Scripts\Build-AllTools.ps1`

各工具的原始碼位置：

| 工具 | 原始碼（`src\Tools\`） | 說明 |
|---|---|---|
| AccountTool | `AccountTool\` | 帳號維護、密碼重設與雜湊驗證 |
| DbInitializer | `DbInitializer\` | 資料庫初始化 |
| DbMigrate | `DbMigrate\` | 資料庫遷移 |
| DevLauncher | `DevLauncher\` | 開發啟動器（面板尺寸／解析度模擬） |
| QueryEvents | `QueryEvents\` | 事件日誌查閱 |
| ServiceTestTool | `ServiceTestTool\` | 特權服務 IPC 連線測試 |
| UsbConfigTool | `UsbConfigTool\` | USB 設定工具 |
| UuidTool | `UuidTool\` | 安裝 UUID 查詢 |
| TRIOV2.Simulator | `TRIOV2.Simulator\` | 硬體模擬器 |
| TRIOV2.VisionSimulator | `TRIOV2.VisionSimulator\` | 拍圖辨識模擬器 |
| TRIOV2.ResourceSimulator | `TRIOV2.ResourceSimulator\` | 效能資源監控紀錄器 |
| TRIOV2.DbIoSimulator | `TRIOV2.DbIoSimulator\` | 資料庫 I/O 模擬器 |
| TRIOV2.PerformanceAnalyzer | `TRIOV2.PerformanceAnalyzer\` | 依效能紀錄判定電腦硬體是否足以執行 TRIO V2 |
| PerformanceAnalysisO | `PerformanceAnalysisO\` | 單場測試的效能問題診斷（記憶體洩漏、程式重啟等） |
| Scripts | `Scripts\` | 資料庫維護 Python／C# 腳本、批次發佈腳本 |

測試資料種子腳本（Python，無編譯產出）位於 `Tools\TestDataSeeder\`。

## UI 主題

介面主題由 `Database\system_config.db` 的 `SystemSetting` 表（`Category = 'UI'`、`Key = 'Theme'`）決定，值為 `Light` 或 `Dark`，App 啟動時讀取，修改後需重新啟動 App。
