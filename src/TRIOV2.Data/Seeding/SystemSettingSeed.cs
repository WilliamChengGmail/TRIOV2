using TRIO2026.Core.Entities;

namespace TRIO2026.Data.Seeding;

/// <summary>
/// SystemSetting 種子資料（system_config.db）
/// 
/// 設定分類（依字母排序）：
///   - AccountMgmt    帳號管理設定
///   - AppClose       關閉控制設定
///   - Auth           認證設定
///   - Device         裝置運作模式設定
///   - EventLog       事件日誌歸檔設定
///   - LoginUI        登入介面設定
///   - PasswordPolicy 密碼原則設定（依角色分級）
///   - System         系統全域設定
///   - UsbSecurity    USB 資安專碟專用設定
///   - UserMenu       使用者選單相關設定
/// 
/// 製作者: Office of William
/// </summary>
public static class SystemSettingSeed
{
    public static List<SystemSetting> GetSeedData()
    {
        return new List<SystemSetting>
        {
            // ══════════════════════════════════════
            // AccountMgmt — 帳號管理
            // ══════════════════════════════════════
            new()
            {
                Id = 2,
                Category = "AccountMgmt",
                Key = "user_detail_visible_fields",
                Value = "Username,DisplayName,Role,Status,EmployeeId,Department,Email,LastLogin,PasswordChanged,ForceChange,LockedUntil,FailedCount,Created,CreatedBy,Notes",
                Description = "帳號詳細資料顯示欄位（逗號分隔，移除不需要的欄位即可隱藏）全部欄位 (Username,DisplayName,Role,Status,EmployeeId,Department,Email,LastLogin,PasswordChanged,ForceChange,LockedUntil,FailedCount,Created,CreatedBy,Notes)",
                Remark = "✅ 已實作 — AccountManagementPage.OnViewDetailsClick 讀取過濾"
            },

            // ══════════════════════════════════════
            // AppClose — 關閉控制
            // ══════════════════════════════════════
            new()
            {
                Id = 3,
                Category = "AppClose",
                Key = "button_enabled",
                Value = "0",
                Description = "關閉按鈕是否顯示（0=隱藏, 1=顯示）",
                Remark = "✅ 已實作 — LoginPage.cs 控制 CloseButton 可見性"
            },
            new()
            {
                Id = 4,
                Category = "AppClose",
                Key = "esc_key_enabled",
                Value = "1",
                Description = "ESC 鍵關閉是否啟用（0=停用, 1=啟用）",
                Remark = "✅ 已實作 — AppShell.cs PreviewKeyDown 攔截"
            },
            new()
            {
                Id = 5,
                Category = "AppClose",
                Key = "alt_f4_enabled",
                Value = "0",
                Description = "Alt+F4 關閉是否啟用（0=停用, 1=啟用）",
                Remark = "✅ 已實作 — AppShell.cs Closing 事件攔截"
            },

            // ══════════════════════════════════════
            // Auth — 認證設定
            // ══════════════════════════════════════
            new()
            {
                Id = 7,
                Category = "Auth",
                Key = "init_wait_seconds",
                Value = "2",
                Description = "Init 畫面等待秒數",
                Remark = "✅ 已實作 — InitPage.cs 讀取控制倒數秒數"
            },

            // ══════════════════════════════════════
            // Device — 裝置運作模式
            // ══════════════════════════════════════
            new()
            {
                Id = 11,
                Category = "Device",
                Key = "operation_mode",
                Value = "IntelliPlex",
                Description = "裝置運作模式（Combo=雙模式皆啟用, IntelliPlex=僅 IntelliPlex, Custom=僅 Custom）",
                Remark = "✅ 已實作 — MenuPage.cs 讀取控制功能按鈕啟用狀態"
            },

            // ══════════════════════════════════════
            // EventLog — 事件日誌歸檔
            // ══════════════════════════════════════
            new()
            {
                Id = 12,
                Category = "EventLog",
                Key = "archive_interval",
                Value = "monthly",
                Description = "事件日誌歸檔區間（monthly=按月, weekly=按週, quarterly=按季）",
                Remark = "✅ 已實作 — EventLogArchiveService.cs 讀取控制歸檔週期"
            },
            new()
            {
                Id = 13,
                Category = "EventLog",
                Key = "backup_schedule_days",
                Value = "30",
                Description = "歸檔 DB 搬移至備份目錄的排程天數（預設 30 天）",
                Remark = "✅ 已實作 — EventLogArchiveService.cs 控制備份搬移排程"
            },
            new()
            {
                Id = 14,
                Category = "EventLog",
                Key = "last_archive_date",
                Value = "",
                Description = "上次歸檔執行日期（系統自動更新，格式 yyyy-MM-dd）",
                Remark = "✅ 已實作 — EventLogArchiveService.cs 自動寫入"
            },
            new()
            {
                Id = 15,
                Category = "EventLog",
                Key = "last_backup_date",
                Value = "",
                Description = "上次備份搬移執行日期（系統自動更新，格式 yyyy-MM-dd）",
                Remark = "✅ 已實作 — EventLogArchiveService.cs 自動寫入"
            },

            // ══════════════════════════════════════
            // LoginUI — 登入介面
            // ══════════════════════════════════════

            // ══════════════════════════════════════
            // PasswordPolicy — 密碼原則
            // ══════════════════════════════════════

            // ══════════════════════════════════════
            // System — 系統全域設定
            // ══════════════════════════════════════
            new()
            {
                Id = 33,
                Category = "System",
                Key = "multilanguage_enabled",
                Value = "1",
                Description = "是否啟用多語系功能（1=啟用, 0=停用，停用時以 English 為預設語言）",
                Remark = "✅ 已實作 — UserMenuControl.cs 控制語系按鈕可見性"
            },
            new()
            {
                Id = 34,
                Category = "System",
                Key = "default_language",
                Value = "en",
                Description = "系統預設語系（當未登入或免登入模式時使用，例: en, zh-TW）",
                Remark = "✅ 已實作 — App.xaml.cs 啟動時初始化 + UserMenuControl 免登入模式切換語系時寫入"
            },
            new()
            {
                Id = 35,
                Category = "System",
                Key = "login_screen_language_mode",
                Value = "last_user",
                Description = "登入/首頁畫面的語系決定方式：last_user=依據前一位使用者語系 | fixed=統一使用 default_language",
                Remark = "✅ 已實作 — AppShell 登出/退出時切換語系"
            },
            new()
            {
                Id = 52,
                Category = "System",
                Key = "last_user_language",
                Value = "",
                Description = "前一位使用者的語系設定（系統自動更新，供 login_screen_language_mode=last_user 使用）",
                Remark = "✅ 已實作 — UserMenuControl 切換語系時自動寫入"
            },

            // ══════════════════════════════════════
            // RuntimeDetect — 執行時期動態偵測（Id 901+）
            // 首次啟動時由 InstallationUuidService 自動寫入，禁止手動修改
            // IsReadOnly=1 標記：管理介面不可覆寫此類欄位
            // ══════════════════════════════════════
            new()
            {
                Id = 901,
                Category = "System",
                Key = "installation_uuid",
                Value = "",
                Description = "TRIO2026 安裝實例 UUID（首次啟動時產生，用於 CFS 設定檔安全驗證）",
                Remark = "✅ 已實作 — App 首次啟動時由 InstallationUuidService 自動產生並寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 902,
                Category = "System",
                Key = "installation_timestamp",
                Value = "",
                Description = "TRIO2026 UUID 首次產生時間（yyyy-MM-dd HH:mm:ss）",
                Remark = "✅ 已實作 — 隨 installation_uuid 同時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 903,
                Category = "System",
                Key = "hw_bios_uuid",
                Value = "",
                Description = "首次偵測到的主機板 SMBIOS UUID（硬體識別碼，不可變更）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，用於硬體指紋驗證",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 904,
                Category = "System",
                Key = "hw_machine_name",
                Value = "",
                Description = "首次偵測到的 Windows 電腦名稱（Environment.MachineName）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 905,
                Category = "System",
                Key = "hw_os_version",
                Value = "",
                Description = "首次偵測到的作業系統版本（Environment.OSVersion）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 906,
                Category = "System",
                Key = "hw_processor",
                Value = "",
                Description = "首次偵測到的處理器型號（Win32_Processor.Name）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 907,
                Category = "System",
                Key = "hw_total_memory_gb",
                Value = "",
                Description = "首次偵測到的實體記憶體容量 (GB)（Win32_ComputerSystem.TotalPhysicalMemory）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 908,
                Category = "System",
                Key = "hw_baseboard",
                Value = "",
                Description = "首次偵測到的主機板型號（Win32_BaseBoard.Manufacturer + Product）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 909,
                Category = "System",
                Key = "os_current_user",
                Value = "",
                Description = "首次執行時的 OS 登入帳號（Domain\\Username）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 910,
                Category = "System",
                Key = "os_current_user_groups",
                Value = "",
                Description = "首次執行時登入帳號所屬的本機群組（WindowsIdentity.Groups）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 911,
                Category = "System",
                Key = "os_administrators",
                Value = "",
                Description = "首次偵測到的 Administrators 群組成員（資安基線，net localgroup）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },
            new()
            {
                Id = 912,
                Category = "System",
                Key = "os_users",
                Value = "",
                Description = "首次偵測到的 Users 群組成員（net localgroup）",
                Remark = "✅ 已實作 — InstallationUuidService 首次啟動時寫入，禁止手動修改",
                IsReadOnly = 1,
            },

            // ══════════════════════════════════════
            // UserMenu — 使用者選單
            // ══════════════════════════════════════
            new()
            {
                Id = 36,
                Category = "UserMenu",
                Key = "auto_close_seconds",
                Value = "10",
                Description = "使用者選單自動關閉秒數（預設 10 秒，0=不自動關閉）",
                Remark = "✅ 已實作 — UserMenuControl.cs 讀取控制自動關閉"
            },

            // ══════════════════════════════════════
            // LoginUI — Session Lock（閒置鎖定）
            // ══════════════════════════════════════

            // ══════════════════════════════════════
            // UsbSecurity — USB 資安專碟專用
            // ══════════════════════════════════════
            new()
            {
                Id = 42,
                Category = "UsbSecurity",
                Key = "usb_cybersecurity_enabled",
                Value = "0",
                Description = "USB 資安專碟專用總開關（0=停用, 1=啟用）。停用時所有子功能一律不執行",
                Remark = "✅ 已實作 — UsbSecurityService 總開關"
            },
            new()
            {
                Id = 43,
                Category = "UsbSecurity",
                Key = "usb_auto_format_on_insert",
                Value = "0",
                Description = "偵測到 USB 隨身碟插入時是否觸發快速格式化提示（0=否, 1=是）",
                Remark = "✅ 已實作 — 僅限 Removable Disk，嚴禁完整格式化，使用 exFAT"
            },
            new()
            {
                Id = 44,
                Category = "UsbSecurity",
                Key = "usb_format_confirm_delay_seconds",
                Value = "2",
                Description = "格式化確認對話框中「執行」按鈕的延遲出現秒數（防止誤觸）",
                Remark = "✅ 已實作 — UsbFormatConfirmOverlay 面板按鈕停等 N 秒後才可點選"
            },
            new()
            {
                Id = 45,
                Category = "UsbSecurity",
                Key = "usb_content_scan_enabled",
                Value = "0",
                Description = "是否掃描 USB 內容中已知有風險的檔案（0=否, 1=是）",
                Remark = "✅ 已實作 — 以副檔名黑白名單 + 精確檔名白名單為基礎（air-gapped，不接外部 CVE DB）"
            },
            new()
            {
                Id = 46,
                Category = "UsbSecurity",
                Key = "usb_scan_safe_extensions",
                Value = ".pdf,.csv,.xlsx,.docx,.txt,.png,.jpg,.xml,.json",
                Description = "安全檔案副檔名白名單（逗號分隔），掃描時放行",
                Remark = "✅ 已實作 — 依實際需求調整副檔名清單"
            },
            new()
            {
                Id = 47,
                Category = "UsbSecurity",
                Key = "usb_scan_block_extensions",
                Value = ".exe,.bat,.cmd,.ps1,.vbs,.js,.msi,.scr,.dll,.sys,.com,.inf,.reg,.bin",
                Description = "封鎖檔案副檔名黑名單（逗號分隔），偵測到即報警",
                Remark = "✅ 已實作 — .bin 可透過 usb_scan_allowed_files 排除"
            },
            new()
            {
                Id = 48,
                Category = "UsbSecurity",
                Key = "usb_read_background_check",
                Value = "0",
                Description = "GUI 讀取隨身碟時，背景檢查是否有非法格式檔案（0=否, 1=是並阻擋後續使用, 2=是僅跳出提示訊息由使用者確認）",
                Remark = "✅ 已實作 — USB 插入時依此值決定掃描模式，於 UsbSecurityService.ProcessQueueAsync 觸發"
            },
            new()
            {
                Id = 49,
                Category = "UsbSecurity",
                Key = "usb_format_before_write",
                Value = "0",
                Description = "GUI 寫入隨身碟前是否執行快速格式化（0=否, 1=是）。若功能 1 已執行過則自動跳過",
                Remark = "✅ 設定已預留 — 供後續 GUI 寫入模組介接"
            },
            new()
            {
                Id = 50,
                Category = "UsbSecurity",
                Key = "usb_scan_allowed_files",
                Value = "",
                Description = "儀器專用檔案白名單（逗號分隔精確檔名），優先於 block_extensions。例: firmware_v3.2.bin,calibration_data.bin",
                Remark = "✅ 已實作 — 允許特定檔名繞過副檔名黑名單封鎖"
            },

            // ══════════════════════════════════════
            // DataPage — 數據紀錄頁面設定
            // ══════════════════════════════════════
            new()
            {
                Id = 51,
                Category = "DataPage",
                Key = "data_list_layout",
                Value = "card",
                Description = "清單頁版面配置（card=卡片模式, compact=緊湊列表, table=表格模式）",
                Remark = "✅ 已實作 — DataListPage 讀取此值決定版面"
            },
            // ══════════════════════════════════════
            // UI — 介面設定
            // ══════════════════════════════════════
            new()
            {
                Id = 52,
                Category = "UI",
                Key = "Theme",
                Value = "Dark",
                Description = "使用者介面佈景主題（Dark=深色, Light=暖色淺色）",
                Remark = "✅ 已實作 — App.xaml.cs 根據此值動態載入對應的 Theme Dictionary"
            },
        };
    }
}
