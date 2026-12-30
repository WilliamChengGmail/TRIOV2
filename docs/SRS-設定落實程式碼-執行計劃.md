# 執行計劃：將與 SRS 一致的 DB 設定落實到程式碼

- 依據：`docs/SRS-Gap-帳號分級與資料存取控制.md`、2026.09.22 SRS
- 目標：system_config.db 中的帳號／登入／密碼設定，凡 SRS 已定案者，改為程式碼常數並移除 DB 設定列；SRS 未涵蓋者保留可設定。
- 狀態欄：🟡 待討論　✅ 已決定　⏸ 暫緩
- 討論完成：2026-12-16，全部項目已決定

---

## 一、逐項討論清單

### A. DB 現值與 SRS 一致 → 直接寫死、刪除 DB 列

| # | 設定（Category / Key） | DB 現值 | SRS 依據 | 建議 | 狀態 |
|---|---|---|---|---|---|
| A1 | LoginUI / max_failed_attempts | 5 | TBD-011 失敗 5 次鎖定 | 常數 `MaxFailedAttempts = 5` | ✅ |
| A2 | LoginUI / lockout_minutes | 15 | TBD-011 鎖定 15 分鐘 | 常數 `LockoutMinutes = 15` | ✅ |
| A3 | LoginUI / session_timeout_minutes | 15 | TBD-012 閒置 15 分鐘 | 常數 `IdleLockMinutes = 15` | ✅ |
| A4 | LoginUI / session_timeout_action | lock | TBD-012 不登出、鎖定 | 寫死為鎖定，移除「logout」分支 | ✅ |
| A5 | LoginUI / show_user_dropdown | 0 | TBD-010 無帳號提示 | 刪除下拉選單相關程式碼 | ✅ |

### B. DB 現值與 SRS 不一致 → 改成 SRS 值後寫死

| # | 設定 | DB 現值 | SRS 要求 | 建議 | 狀態 |
|---|---|---|---|---|---|
| B1 | PasswordPolicy / operator_min_length、admin_min_length | 6 / 10 | FR-PWD-004 全角色 8 碼 | 統一 `MinLength = 8` | ✅ |
| B2 | PasswordPolicy / operator_max_length、admin_max_length | 20 / 64 | 未規定 | 統一 `MaxLength = 32` | ✅ |
| B3 | PasswordPolicy / operator_require_*、admin_require_* | 依角色不同 | 英文＋數字 | 統一「至少 1 英文字母＋1 數字」，不分大小寫、不要求符號（符號允許輸入） | ✅ |
| B4 | PasswordPolicy / enabled | 1 | 政策必須存在 | 寫死啟用，刪除開關 | ✅ |
| B5 | PasswordPolicy / numeric_keypad_only | 0 | 與「英文＋數字」衝突 | 刪除，暫時密碼改依 B3 產生 | ✅ |
| B6 | LoginUI / lock_screen_admin_action、lock_screen_switch_user_enabled | logout / 0 | TBD-012 非實驗中，任何帳號驗證身分後可強制登出 | ✅ 依 SRS 寫死：非實驗中顯示「強制登出」，任何帳號驗證後登出並回登入頁；實驗中不顯示 |  |

### C. SRS 未涵蓋 → 需決定保留設定或寫死

| # | 設定 | DB 現值 | 說明 | 狀態 |
|---|---|---|---|---|
| C1 | Auth / login_required、guest_*、default_role_level | 0 / … | ✅ 寫死必須登入；刪除 login_required、guest_*、default_role_level 設定（guest／local_operator 程式碼移除另列任務） |  |
| C2 | LoginUI / remember_password_enabled | 0 | ✅ 永久關閉，刪除設定與 UI |  |
| C3 | LoginUI / session_timeout_warning_seconds、session_timeout_countdown_visible | 60 / 0 | ✅ 寫死現值：預警 60 秒、不顯示倒數，刪除設定 |  |
| C4 | AccountMgmt / account_lock_enabled | 0 | ✅ 移除手動鎖定功能與設定；保留失敗自動鎖定與 Admin 解鎖 |  |
| C5 | AccountMgmt / user_detail_visible_fields | 15 個欄位 | ⏸ 保留為設定，帳號管理改版時再處理 |  |

### D. SRS 有規定但 DB 尚無設定 → 直接以程式常數新增（不進 DB）

| # | 規則 | SRS 依據 | 狀態 |
|---|---|---|---|
| D1 | Active User 上限 100 組 | FR-USR-001 | ✅ 只建常數 |
| D2 | 同時至多 1 個 Active Admin | FR-ADM-001／004 | ✅ 只建常數 |
| D3 | 實驗 Data 保存 90 天（產生日 +91 天刪除） | FR-DATA-001、§13 | ✅ 只建常數 |
| D4 | 暫時密碼有效期限 5 分鐘（採 FR-PWD-003；需回報需求方修正 TBD-015） | FR-PWD-003／TBD-015 | ✅ 只建常數 |
| D5 | 帳號名稱忽略大小寫 | FR-ROOT-002、FR-SVC-002 | ✅ 只建常數 |

---

## 二、決定後要刪除的 DB 設定列

| Category | Key |
|---|---|
| LoginUI | max_failed_attempts、lockout_minutes、session_timeout_minutes、session_timeout_action、session_timeout_warning_seconds、session_timeout_countdown_visible、show_user_dropdown、remember_password_enabled、lock_screen_switch_user_enabled、lock_screen_admin_action |
| PasswordPolicy | 全部（enabled、operator_*、admin_*、numeric_keypad_only） |
| Auth | login_required、default_role_level、guest_account_username、guest_account_display_name、guest_login_enabled、guest_multilanguage_enabled |
| AccountMgmt | account_lock_enabled |

保留：AccountMgmt / user_detail_visible_fields，以及非帳號類設定（AppClose、EventLog、System、UserMenu、UsbSecurity 等）。

## 三、實作結果（2026-12-16，分支 feature/srs-security-config）

- 新增 `TRIOV2.Core/Security/SecurityPolicy.cs` 集中所有常數（含 D 類）。
- `SystemSettingService` 刪除 29 個屬性；呼叫端改用 `SecurityPolicy`。
- `DatabaseInitializer` 啟動時刪除上表 29 筆設定；`SystemSettingSeed` 同步移除。
- 密碼政策統一（`PasswordPolicyService`）；暫時密碼改 8 碼英數。
- 登入頁移除帳號下拉、記住密碼、Guest 免密碼登入、純數字鍵盤；每次啟動清除舊版記憶的帳密。
- 一律需要登入：移除免登入（local_operator／InitPage 導向）分支。`InitPage`、`IsGuestLogin` 等程式碼仍在，列入後續 Guest 清理。（2026-12-29 更新：Guest 殘留已清理；InitPage 與 `init_wait_seconds` 已移除。）
- 鎖定畫面：按鈕改為「強制登出」，任何帳號驗證後可登出；實驗進行中（`IRunExecutionService` 狀態非 Idle／Completed／Stopped）不顯示。
- 帳號管理：移除手動鎖定；**解鎖按鈕改為帳號被鎖定時一律顯示**（原本受 account_lock_enabled=0 影響，連解鎖也隱藏）。

驗證（模擬器）：登入頁無下拉與記住密碼 ✅；DB 只剩保留設定 ✅；修改密碼顯示 8～32 碼／英文字母／數字 ✅；operator 失敗 5 次鎖 15 分鐘 ✅；Admin 解鎖 ✅。
未驗證：閒置 15 分鐘鎖定與鎖定畫面強制登出（需等待 15 分鐘）、暫時密碼格式、實驗中隱藏強制登出。

## 四、實作步驟（原規劃）

1. **新增 `TRIOV2.Core/Security/SecurityPolicy.cs`**：集中所有 A、B、D 類常數，附 SRS 需求編號註解。
2. **改寫讀取端**：`SystemSettingService` 對應屬性改回傳常數（或刪除屬性），呼叫端 `AuthService`、`PasswordPolicyService`、`IdleTimerService`、`LockScreenOverlay`、`LoginPage`、`AccountManagementService` 改用 `SecurityPolicy`。
3. **合併密碼政策**：`PasswordPolicyService` 移除依角色分流，改單一規則；更新錯誤訊息多語字串。
4. **移除 DB 設定**：
   - `SystemSettingSeed.cs` 刪除對應種子。
   - `DatabaseInitializer` 新增一次性清理：`DELETE FROM SystemSetting WHERE Category=... AND Key IN (...)`，讓既有機台的 system_config.db 同步移除。
   - 設定頁若有顯示這些項目，一併移除 UI。
5. **刪除不再需要的程式碼**：帳號下拉選單、session_timeout_action 的 logout 分支、numeric_keypad_only 純數字密碼產生。
6. **驗證**：建置；模擬器測登入失敗 5 次鎖定、閒置鎖定、密碼 8 碼英數規則、鎖定畫面強制登出；確認舊 db 啟動後設定列已清除。
7. **更新文件**：差異報告標記已落實項目。

## 五、不在本計劃範圍

Root 角色、單一 Admin 轉移、升降級、Service 復原工具、90 天自動刪除排程等功能性開發，另立計劃；本計劃只處理「設定 → 程式碼」與其直接影響的邏輯（D 類只建立常數，功能另做）。
