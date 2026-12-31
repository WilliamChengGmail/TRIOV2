# 差異報告：2026.09.22 SRS「帳號分級與資料存取控制」vs. TRIOV2 現行系統

- 報告日期：2026-12-16
- 比對基準：分支 `feature/run-program-wizard`（commit 621978d）之 `src/`
- 方法：靜態閱讀程式碼與種子資料，未執行實機驗證；標「未發現」表示搜尋範圍內找不到。
- 圖例：✅ 已符合　⚠️ 部分符合／行為不同　❌ 未實作

---

## 0. 摘要

| 面向 | 狀態 | 最主要差異 |
|---|---|---|
| 角色模型 | ❌ | 現行 3 級（Operator=1、Service=2、Admin=3），**沒有 Root**；SRS 要 4 級 Root／Service／Admin／User |
| 出廠帳號 | ⚠️ | 現有 admin／service／operator／guest／local_operator；無 `plexbio_root`；多了 operator、guest |
| 帳號名稱大小寫 | ❌ | 登入比對大小寫敏感；SRS 要求 root／service 忽略大小寫 |
| 密碼政策 | ⚠️ | 依角色分兩套（Operator 6 碼、Admin/Service 10 碼＋複雜度）；SRS 定案「全角色共用 8 碼、英文＋數字」 |
| 失敗鎖定 | ✅ | 5 次鎖 15 分鐘已實作（需確認 `account_lock_enabled=0` 是否關掉此功能） |
| 閒置處理 | ✅ | 15 分鐘鎖定、不登出（session_timeout_action=lock） |
| 暫時密碼／首登強制改密碼 | ⚠️ | 有 ForcePasswordChange 與隨機暫時密碼；無有效期限、無「固定字串」機制、未確認登入時強制 |
| Admin 唯一性 | ❌ | 允許多個 Admin，只擋「最後一個 Admin」被移除；SRS 要「至多一個 Active Admin」並在登出後轉移 |
| 升降級 | ❌ | `UpdateUserProfileAsync` 未實作，無 User↔Admin 升降級 |
| User 上限 100 | ❌ | 未發現上限檢查 |
| 同名帳號 | ❌ | 現行連已刪除帳號也不可同名；SRS 允許與已刪除帳號同名，並以唯一識別碼區隔 |
| 權限強制層 | ❌ | 檢查散落在 UI；`AccountManagementService` 不驗呼叫者角色；`HasPermission` 無人呼叫 |
| Data 隔離 | ⚠️ | 資料列表已依 OperatorUserId 過濾，但只在 UI 層；匯出未確認 |
| Data 90 天自動刪除 | ❌ | 未發現；只有事件 Log 的封存（非刪除） |
| 稽核 | ⚠️ | 有 system_event.db 記登入、鎖定等；缺 Data 檢視/匯出稽核、自動刪除紀錄、Root 歷程 |
| Service 密碼復原 | ❌ | 只有開發用 `Tools/AccountTool`（不部署、無簽章）；有安裝 UUID 可作基礎 |

---

## 1. 帳號角色（SRS §3）

| SRS | 現行 | 狀態 |
|---|---|---|
| 4 角色：Root／Service／Admin／User | `Core/Enums/RoleLevel.cs`：Operator=1、Service=2、Admin=3 | ❌ 缺 Root |
| User 改稱 | 現行稱 Operator | ⚠️ 命名不同，UI 與多語字串需調整 |
| 角色出廠數量：Root 1、Service 1、Admin 1、User ≤100 | `Data/Seeding/UserSeed.cs`：admin、service、operator、guest(99)、local_operator(100) | ⚠️ |

**另需決策**：guest（免密碼訪客）、local_operator（免登入模式）不在 SRS 四角色內。SRS TBD-005 提到「需視角色設定(Guest)」，應決定保留或移除，並寫入權限矩陣。

---

## 2. Root 帳號（SRS §4.1）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-ROOT-001 最高權限帳號 | 無 | ❌ |
| FR-ROOT-002 固定名稱 `plexbio_root`、忽略大小寫 | 無；登入比對為大小寫敏感（`AuthService.cs:58-59`） | ❌ |
| FR-ROOT-003 密碼僅 PlexBio 掌握、不可經一般 UI 變更 | 無；且「修改密碼」按鈕對所有角色開放（`UserMenuControl.xaml.cs:232-234`） | ❌ |
| FR-ROOT-004 複雜度（16 碼以上 vs Larry 8 碼，[check]） | 無 | ❌（需先定案） |
| FR-ROOT-005 稽核、不出現在帳號列表 | 無 | ❌ |
| FR-ROOT-006 Root 功能：管理所有帳號、依 UUID 產生 Service 密碼／帳號、出廠自檢、清空 User（假刪除）、Root 歷程查詢、檢視安裝 Admin 資料 | 全部未實作 | ❌ |

---

## 3. Service 帳號（SRS §4.2）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-SVC-001 出廠自動建立 1 組 | `UserSeed` 建立 service（Id 2） | ✅ |
| FR-SVC-002 名稱 `service`、忽略大小寫 | 名稱相同，但登入大小寫敏感 | ⚠️ |
| FR-SVC-002 初始密碼隨機、首登強制修改、唯一一組 | `SeedCredentialProvider` 產生 16 碼隨機密碼、ForcePasswordChange=1；UI 不能建立 Service，刪除也擋 Service | ⚠️ 初始密碼目前印在 console，交付方式待定 |
| FR-SVC-003 維護設定、Log／Setting 檢視、帳號管理 | Service 登入後進 ServiceModePage（`AppShell.xaml.cs:391-400`）；**帳號管理按鈕只對 Admin 顯示**（`UserMenuControl.xaml.cs:236-239`） | ⚠️ Service 無法管理帳號 |
| FR-SVC-004 建立/改密碼/刪除 Admin 與 User、升降級 | 無（升降級整體未實作） | ❌ |
| FR-SVC-005 Service Mode 不顯示 Program、Data | Service 直接進 Service Mode、隱藏 Home | ✅（需實機確認無其他入口） |
| FR-SVC-006/007 不得執行實驗、不得看 Data，只能看/匯出 Log、Setting | UI 導向上成立；無資料層強制 | ⚠️ |
| FR-SVC-008 權限需由控制層強制，不得只靠隱藏 UI | 未實作 | ❌ |

---

## 4. Admin 帳號（SRS §4.3）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-ADM-001 安裝時建立驗證用 Admin，出廠自檢後假刪除、資料永久保存僅 Root 可查 | 有種子 admin，但無「出廠自檢後假刪除」流程，也無「僅 Root 可查」 | ❌ |
| FR-ADM-001 任何時刻僅一組 Active Admin | 允許多個 Admin；`CountActiveAdminsAsync` 只防止移除最後一個 Admin | ❌ 規則相反 |
| FR-ADM-002 具 User 全部功能 | Admin 進 MenuPage，可執行 Program | ✅ |
| FR-ADM-003 建 User 不得與 Active 帳號同名、**可與已刪除帳號同名** | 建立時連已刪除帳號都視為重複；保留字含 `admin` | ❌ |
| FR-ADM-003 修改密碼後須首登強制變更 | 重設密碼設 ForcePasswordChange=1（`AccountManagementService.cs:257-289`） | ✅（登入端是否強制待確認） |
| FR-ADM-003 刪除不可恢復（假刪除） | 軟刪除，UI 無恢復功能 | ✅ |
| FR-ADM-003 User 升為 Admin | 未實作（`UpdateUserProfileAsync` 拋 NotImplementedException） | ❌ |
| FR-ADM-004 Admin 不能自降、允許零 Admin、開機無 Admin 提醒、登出後轉移 | 全部未實作 | ❌ |
| FR-ADM-005 檢視所有 User Data | 資料列表 Admin 可選 My／All／Custom（`DataListPage.xaml.cs:125-147`） | ✅ |
| FR-ADM-006 使用者查詢（含已刪除、刪除時間、刪除者、唯一識別碼、90 天內資料） | 列表只列未刪除帳號；User 無 UUID 欄位（只有 int Id） | ❌ 進階查詢缺 |
| FR-ADM-007 帳號資訊：帳號、密碼、備註 | 有 Notes；另有 DisplayName、EmployeeId、Email、Department | ⚠️ 欄位比 SRS 多，需確認是否保留 |
| FR-ADM-008 Data 存取稽核 | 未發現檢視/匯出 Data 的稽核紀錄 | ❌ |

---

## 5. User 帳號（SRS §4.4）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-USR-001 最多 100 組 Active，達上限顯示錯誤 | 未發現上限 | ❌ |
| FR-USR-002 執行授權的 Program | Operator 可進 MenuPage | ✅ |
| FR-USR-003 只看自己的 Data | 非 Admin 依 `OperatorUserId == 自己` 過濾 | ✅ |
| FR-USR-004 由後端/資料層強制 | 過濾寫在 `DataListPage` code-behind | ❌ |
| FR-USR-005/006 匯出自身 Log 與 Setting，不得取得他人資料 | 未確認有 User 自身 Log／Setting 匯出；資料匯出的權限未檢查 | ⚠️ 待確認 |
| FR-USR-007 帳號資訊 | 同 FR-ADM-007 | ⚠️ |
| FR-USR-008 匯出稽核（含雜湊） | 未發現 | ❌ |

---

## 6. 權限矩陣（SRS §5）

現行**沒有集中式權限矩陣**，判斷散落在 `AppShell`、`UserMenuControl`、`DataListPage` 等 UI 程式；`SessionService.HasPermission` 沒有呼叫端。

| 功能 | SRS（Root/Svc/Adm/User） | 現行（Svc/Adm/Operator） | 差異 |
|---|---|---|---|
| 實驗操作、執行 Program | ✕/✕/✓/✓ | ✕/✓/✓ | ✅ |
| 檢視自身 Data | ✕/✕/✓/✓ | –/✓/✓ | ✅ |
| 檢視所有 User Data | ✕/✕/✓/✕ | –/✓/✕ | ✅ |
| 檢視/匯出所有使用者 Log | ✓/✓/✓/✕ | 未發現 Log 頁的角色限制 | ⚠️ |
| 建立／改密碼／刪除 User | ✓/✓/✓/✕ | ✕/✓/✕ | ❌ Service 不行 |
| User↔Admin 升降級 | ✓/✓/✓(只升)/✕ | 無此功能 | ❌ |
| 儀器維護 | ✕/✓/✕/✕ | Service Mode 限 RoleLevel==2 | ✅ |
| 關機 | ✓/✓/✓/待確認（Larry：User 可） | 需 RoleLevel ≥ 2 重新登入 | ⚠️ Operator 不可關機；**Admin 須重新登入** |

---

## 7. 資料保存（SRS §6）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-DATA-001/002 實驗 Data 保存 90 天後自動刪除（產生日 +91 天刪除） | 未發現 | ❌ |
| FR-DATA-004 自動刪除紀錄；安裝後第一組 Admin 資料永久保存 | 未發現 | ❌ |
| FR-DATA-005 刪除不可由一般 UI 復原 | 無刪除功能，不適用 | – |
| 事件 Log | `EventLogArchiveService` 按月封存至 `system_event_{period}.db`，是封存非刪除 | ⚠️ 與 SRS 期限規則需對齊 |

---

## 8. 登入與登出（SRS §7）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-AUTH-001~004 帳號提示（最常用 5~10 組） | **SRS TBD-010 定案「無帳號提示」**；現行登入頁有使用者下拉清單（`LoginViewModel.cs:98-107`），但 DB 預設 `show_user_dropdown=0` 為關閉 | ⚠️ 預設符合；設定可被打開 |
| FR-AUTH-003 不顯示敏感角色資訊 | 若打開下拉清單會列出 service、admin | ⚠️ |
| FR-AUTH-005 登出清除工作階段 | `AppShell.xaml.cs:385-388` | ✅ |
| FR-AUTH-006 / TBD-012 閒置 15 分鐘鎖定、不登出；未實驗時任何帳號可驗證後強制登出 | 閒置 15 分鐘鎖定 ✅；鎖定畫面的「切換使用者」預設關閉，Admin 介入預設「登出」 | ⚠️ SRS 要「任何帳號」驗證後可強制登出，現行限 Admin；且未檢查「機台是否實驗中」 |
| FR-AUTH-007 / TBD-011 失敗 5 次鎖 15 分鐘、Admin 可立即解鎖 | `AuthService.cs:106-118`、`AccountManagementService.cs:226-242` | ✅（需確認 `account_lock_enabled=0` 的作用） |
| login_required | 預設 0，可免登入以 guest 使用 | ⚠️ SRS 未提及免登入模式，需決策 |

---

## 9. 密碼修改與管控（SRS §8）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-PWD-001 / TBD-014 admin+service → user 重設採「固定字串」，可在 Service 介面逐台設定、不顯示於機台 | 現行為**隨機**暫時密碼，並顯示給操作者 | ❌ |
| FR-PWD-001 root → service 經小程式寫入 DB、提供明碼 init password | 無 | ❌ |
| FR-PWD-002 首次登入強制修改，完成前不得進入功能頁 | 有 ForcePasswordChange 旗標；登入端強制流程未確認 | ⚠️ 需實機驗證 |
| FR-PWD-003 / TBD-015 暫時密碼有效期限（Larry 5 分鐘；表格寫 1 天，兩者矛盾） | 無有效期限 | ❌（期限需先定案） |
| FR-PWD-004 全角色共用：最少 8 碼、英文＋數字 | Operator 最少 6、Admin/Service 最少 10＋大小寫＋特殊字元；`numeric_keypad_only` 可限純數字 | ❌ 與定案不符 |
| 密碼不寫入 Log | EventLogService 未見密碼值 | ✅（未逐一稽核呼叫端） |

---

## 10. Service 密碼復原（SRS §9、§10）

| 需求 | 現行 | 狀態 |
|---|---|---|
| FR-REC-001 以 UUID 的專用工具重設 Service 密碼 | `Tools/AccountTool` 為開發用、不部署；重設後 ForcePasswordChange=0（與 SRS 要求相反） | ❌ |
| FR-REC-002 UUID 驗證、TBD-016 需 PlexBio 簽章 | 有 `InstallationUuidService`（installation_uuid ＋ BIOS UUID 快照，存在 system_config.db）可作基礎；無簽章驗證 | ⚠️ |
| FR-REC-003 一次性、不可跨機、不可改時間繞過 | 無 | ❌ |
| FR-REC-004/005 復原後首登改密、稽核 | 無 | ❌ |
| NFR-SEC-001 禁止共用固定密碼 | 種子密碼每台隨機產生 | ✅ |
| NFR-SEC-002 密碼不可逆保存 | BCrypt work factor 12 | ✅ |
| §10 禁止明文固定密碼 | `Database/seed_credentials.json` 可放明文，讀取後覆寫刪除；未注入 hasher 時有 `$2a$12$PLACEHOLDER_{pwd}` 後備（內含明文） | ⚠️ 建議移除 placeholder 後備 |

---

## 11. 非功能安全需求

| 需求 | 現行 | 狀態 |
|---|---|---|
| NFR-SEC-003 高權限操作不可竄改稽核 | 有 system_event.db，但無防竄改（簽章/雜湊鏈） | ⚠️ |
| NFR-SEC-004 最小權限 | 角色限制只在 UI | ⚠️ |
| NFR-SEC-005 權限檢查套用到 UI、服務、資料層、匯出 | 只有 UI；服務層不驗角色 | ❌ |
| NFR-SEC-006 認證資訊不入 Log/匯出/截圖 | 首次啟動把種子密碼印在 console；使用者 CSV 匯出不含密碼 | ⚠️ |

---

## 12. 建議實作順序

1. **權限模型重構**（基礎）：新增 Root 角色、改名 Operator→User，建立集中的權限矩陣與服務層檢查，`AccountManagementService` 改為驗證呼叫者角色。
2. **帳號規則**：單一 Active Admin 與登出後轉移、User↔Admin 升降級、100 組上限、可與已刪除帳號同名、User 加唯一識別碼（GUID）、帳號名稱忽略大小寫。
3. **密碼政策統一**：8 碼英數共用政策；暫時密碼改固定字串＋有效期限；確認登入端強制改密碼。
4. **登入頁**：移除帳號下拉提示程式碼（預設已關閉）；鎖定畫面的強制登出改為「任何帳號、非實驗中」。
5. **Service 權限**：開放 Service 帳號管理（含 Admin）；Service 不得看 Data 改由資料層強制。
6. **資料保存**：90 天自動刪除排程＋刪除紀錄、首組 Admin 資料永久保存。
7. **Root 與復原工具**：Root 功能頁、出廠自檢、UUID＋簽章的一次性 Service 密碼復原工具。
8. **稽核**：Data 檢視/匯出、自動刪除、Root 操作的稽核事件。

## 13. SRS 本身需釐清的矛盾

- **Root 密碼長度**：FR-ROOT-004 建議 16 碼以上，但 Larry 意見與 FR-PWD-004 為全角色 8 碼。
- **暫時密碼有效期限**：FR-PWD-003 為 5 分鐘，TBD-015 為一天。
- **使用者重設方式**：FR-PWD-001 寫「產生暫時密碼提供給 Service」，TBD-014 寫採「固定字串」。
- **Admin 降級**：權限矩陣寫 Admin 不可降級為 User；TBD-002 寫「可以升降級 Admin Role」。
- **Service 修改 Admin 密碼**：權限矩陣與 §13 都寫可以，但 FR-SVC-004 只列「修改自己與使用者密碼」。
- **Guest 與免登入模式**：系統目前已有 guest 與 local_operator，SRS 未定義。
- **保存期限**：§13 寫「產生日期 +91 天為刪除日期」，與「90 天」的邊界日需寫清楚。

---

## 進度更新（2026-12-16）：服務層權限檢查（FR-SVC-008、FR-USR-004、NFR-SEC-005）

- 新增 `TRIOV2.App/Services/AccessControlService.cs`：權限一律以登入 Session 判斷，拒絕時寫入稽核 Log（`WRN-9015 AccessDenied`）。
- `AccountManagementService`：所有寫入操作先檢查可管理帳號（目前僅 Admin），不足回傳 `ERROR_PERMISSION`；查詢不足拋出 `UnauthorizedAccessException`。操作者改取自 Session，不再信任呼叫端傳入的帳號名稱。
- Data：列表、操作者篩選清單、明細頁、匯出（`DataExportService`）全部經 `AccessControlService` 限定範圍；匯出時任一筆非本人 Data 即整批拒絕。
- `AppShell` 導航：非 Admin 無法進入帳號管理頁。
- 模擬器驗證：Admin 帳號管理／建立／刪除正常、Data 顯示全部 38 筆；新建 User 只看到自己的 0 筆、選單無帳號管理。權限拒絕路徑因畫面本身已隱藏入口，未能從畫面觸發。

## 進度更新（2026-12-22）：帳號名稱忽略大小寫（FR-ROOT-002、FR-SVC-002）

- 新增 `UserQueryExtensions.WhereUsername`（SQLite NOCASE）；登入、鎖定畫面驗證、帳號查詢、建立帳號重名檢查皆改用。密碼仍區分大小寫。
- `main.db` 啟動時建立唯一索引 `IX_User_Username_NoCase`；若舊 DB 已有僅大小寫不同的帳號，則略過並寫警告 Log，登入時以完全相符者優先。
- 種子補入、「不可刪除／停用自己」檢查、`AccountTool` 同步改為忽略大小寫。
- 驗證：以 DB 副本直接呼叫服務，18 項全數通過，含上次未驗證的權限拒絕（未登入／Operator 呼叫帳號管理、存取他人 Data）。尚未驗證稽核 Log 是否寫入。
- **已修正**：`AuthService.LoginAsync` 原將 `LockedUntil` 解析為本地時間卻與 UTC 比較，UTC+8 機台實際鎖定約 8 小時 15 分；改為明確以 UTC 解析，符合 FR-AUTH-007 的 15 分鐘。先前「鎖 15 分鐘已驗證」只確認了 DB 寫入值；本次於 UTC+8 以 DB 副本驗證鎖定、到期前仍鎖定、到期後可登入並重新計次（到期以改寫 DB 時間模擬）。

## 進度更新（2026-12-24）：暫時密碼 5 分鐘有效期限（FR-PWD-003）

- 期限採 5 分鐘（已定案，`SecurityPolicy.TemporaryPasswordValidMinutes`）；§13 與 TBD-015「一天」的矛盾以此為準。
- `User` 新增 `TempPasswordExpiresAt`（UTC，ISO8601；null＝無期限）。`main.db` 啟動時以 `ALTER TABLE` 補欄位（同 `IsDeleted` 作法），模型快照同步更新，未新增 Migration。
- Admin 建立帳號、重設密碼時寫入「現在 + 5 分鐘」；使用者變更密碼成功後清空。種子帳號與既有帳號維持 null，不受影響。
- `AuthService.LoginAsync`：密碼正確但暫時密碼已逾期時回傳 `AuthResult.TemporaryPasswordExpired`，**不計入失敗次數**，需請 Admin 重設；密碼錯誤仍依原流程計次。期限以 UTC 明確解析，無法解析的值視為已逾期。
- 登入頁、Service Mode 登入顯示新訊息 `Login.TempPasswordExpired`；帳號管理的暫時密碼對話框加註 `AccountMgmt.TempPasswordValidity`（「此密碼 5 分鐘內有效」）。兩者皆為新 key，既有 DB 啟動時會補入。
- 驗證：以 `main.db` 副本直接呼叫服務，13 項全數通過（建立／重設寫入期限、期限內可登入、逾期拒絕且不計次、逾期加錯誤密碼仍為密碼錯誤、UTC+8 下剩 1 分鐘仍可登入、改密碼清空期限、null 與無法解析值）。逾期以改寫 DB 時間模擬。
- 尚未驗證：模擬器畫面操作（錯誤訊息與對話框文字顯示）、從零建立全新 DB 時欄位是否補上。
- 未處理：`AccountTool` 重設密碼不寫期限（工具用途，維持無期限）；FR-PWD-001／TBD-014「固定字串」重設方式仍待釐清。

## 進度更新（2026-12-24）：帳號數量上限（FR-USR-001、FR-ADM-001）

- **User 上限 100**：計入所有未刪除的 User，**含停用中**；不計系統內建的 guest／local_operator，Admin、Service 也不計。達上限時建立帳號回傳 `ERROR_MAX_USERS`；刪除帳號可釋出名額。
- **Active Admin 上限 1**：已有 Active Admin 時，建立 Admin 或啟用停用中的 Admin 皆回傳 `ERROR_MAX_ADMINS`。
- 既有 DB 若已有多個 Active Admin，不會自動停用，由 Admin 自行停用或刪除多餘帳號；停用後無法再啟用。
- 錯誤訊息新增 `AccountMgmt.ErrorMaxUsers`、`AccountMgmt.ErrorMaxAdmins`（四種語言）。
- **限制**：升降級與登出後轉移（FR-ADM-003／004）尚未實作，因此目前無法從畫面更換 Admin（不能刪除自己，也不能先建立第二位）。此兩項應優先補上。
- 驗證：以全新 DB 與 `main.db` 副本直接呼叫服務，上限相關項目全數通過。同時確認從零建立的 `main.db` 有 `TempPasswordExpiresAt` 欄位，建立帳號、期限內登入、逾期拒絕皆正常。
- **一併修正（既有問題）**：`Login.AccountDisabled`、`Login.AccountLocked` 在種子中重複定義，全新機台建立 `system_config.db` 時違反唯一索引而初始化失敗；已移除重複定義，現有機台文字不變。修正後四個 DB 皆可從零建立，重複啟動亦正常。
- 尚未驗證：模擬器畫面上的錯誤訊息顯示。

## 進度更新（2026-12-28）：Admin 轉移與開機無 Admin 提醒（FR-ADM）

**使用者定案規則（2026-12-28）**：系統為單一帳號登入，不會有多個帳號同時登入。
- 任何時刻至多一組 Admin Role 帳號。
- 目前的 Admin 無法將自己降級為 User（§13「Admin 降級」矛盾以此為準：只能透過轉移卸任）。
- 目前的 Admin 可指定接任的帳號；處於停權、鎖定或非 Active 的帳號不可被選取。
- 系統允許沒有 Admin 帳號；開機後若沒有 Admin，跳出提醒訊息。
- 被指定為 Admin 的帳號與目前的 Admin，皆在目前帳號正常登出後，由系統進行 Admin Role 轉移（接任者升為 Admin，原 Admin 改為 User）。

**實作**
- `User.AdminTransferRequestedAt`（UTC；非 null＝待接任 Admin，全系統最多一筆）；`main.db` 啟動時以 `ALTER TABLE` 補欄位，模型快照同步，未新增 Migration。待轉移存在 DB，App 關閉或當機後仍保留到下次正常登出。
- `AccountManagementService`：
  - `RequestAdminTransferAsync`：僅 Admin 可指定；接任者須為未刪除、啟用中、**目前未因登入失敗鎖定**的一般 User，不可為自己或 guest／local_operator，否則回傳 `ERROR_TRANSFER_TARGET`。再次指定會取代前一位。帳號管理頁以 `IsSelectableTransferTarget` 判斷，不符者不顯示「指定接任 Admin」按鈕；鎖定到期即視為未鎖定（`AuthService.IsLockedNow`）。
  - `CancelAdminTransferAsync`：取消待轉移。停用或刪除接任者時也會自動取消。
  - `ApplyPendingAdminTransferOnLogoutAsync`：Admin 正常登出、清除 Session 前執行，一次 `SaveChanges` 完成角色交換。接任者已刪除、停用或非 User 時取消轉移，原 Admin 不變；指定後才發生的登入鎖定（15 分鐘自動解除）不取消轉移。
- **正常登出的定義**：使用者選單的「登出」與「登出並關閉」。鎖定畫面強制登出、改密碼後的強制重新登入、App 異常結束都不算，待轉移會保留。
- 帳號管理頁：Admin 選取啟用中的 User 時顯示「指定接任 Admin」或「取消 Admin 轉移」，選取的帳號標示「待接任 Admin」。登出確認視窗會說明「登出後 {0} 將接任 Admin」；登出回到登入頁後顯示轉移結果。
- 開機檢查：`AppShell` 進入登入頁後，若沒有啟用中且未刪除的 Admin，記 `WRN-8012` 並跳出提醒。停用中的 Admin 不算。
- 事件代碼：`INF-8008` 指定、`INF-8009` 取消、`INF-8010` 完成、`WRN-8011` 轉移未執行、`WRN-8012` 開機無 Admin（Id 107–111）。新字串 14 個 key × 4 語系。
- 驗證：以全新 DB 與現有 DB 副本執行初始化（含重複啟動），欄位、字串、事件代碼皆補入；以 DB 副本直接呼叫服務，29 項全數通過（資格檢查含鎖定中不可指定、鎖定到期可指定、取代、取消、停用／刪除自動取消、非 Admin 登出不轉移、轉移後 Admin 仍為 1 且 User 計數不變、接任者失格時取消、原 Admin 降級後無法再指定、無 Admin 計數）。
- 尚未驗證：模擬器畫面操作（按鈕、確認視窗、登出結果訊息、開機提醒）。
- 未處理：沒有 Admin 時由誰建立 Admin（SRS 寫 Service 可管理帳號，Service 帳號管理尚未實作）；開機提醒文字目前請使用者聯絡服務人員。

## 進度更新（2026-12-28）：Service 帳號權限（FR-SVC-003～007）

**使用者定案規則（2026-12-28）**
- Service 帳號登入後，不會執行 IntelliPlex program 或 Custom program 的操作。
- Service 可修改包含自己在內所有人的密碼，但不可修改 Root 的密碼（§13「Service 修改 Admin 密碼」矛盾以此為準：可以）。
- 系統初始化時就有一個預設 admin 帳號，且為 Admin Role（`UserSeed` Id 1，既有）。
- Service 在使用者管理介面可指定任何帳號為 Admin；鎖定、停用、非 Active 的帳號不可選取；Service 不可成為 Admin Role。
- Service 介面中變更 Admin Role **立即生效**，但須先再次確認。
- 系統缺少 Admin Role 時，Service 登出前跳出提醒。

**實作**
- `AccessControlService`：新增 `IsService`、`CanOpenAccountManagement`（Admin／Service）、`DemandAccountManagementView`、`TryDemandService`。`CanManageAccounts` 維持只有 Admin（建立、刪除、停用／啟用、解鎖、登出後轉移）。
- `AccountManagementService`：
  - `GetAllManagedUsersAsync` 開放 Service 讀取。
  - `ResetPasswordAsync`：Service 可重設 User／Service／Admin（RoleLevel 1–3）密碼，Root（未來角色）自動排除（`CanServiceResetPasswordOf`）。Service 自己的密碼走既有「變更密碼」，以重設改自己（Admin、Service 皆同）回傳 `ERROR_SELF`，避免 5 分鐘暫時密碼把自己鎖在外面。
  - `AssignAdminByServiceAsync`：僅 Service；接任資格同 Admin 轉移（啟用中、未鎖定、未刪除的一般 User，Service 不符）。一次 `SaveChanges` 內接任者升為 Admin、其他所有未刪除的 Admin Role（含停用中）改為 User，並清除 Admin 先前指定的待轉移。事件 `INF-8013`（Id 112）。
- 帳號管理頁：Service 只看到「檢視詳細資料」「重設密碼」（不含自己、系統帳號、Root）與「設為 Admin」；「新增帳號」只對 Admin 顯示。「設為 Admin」先顯示確認視窗：「確認後 {0} 將立即成為 Admin」，若有現任 Admin 加註「目前的 Admin（…）將同時改為 User」，確認後才變更。
- 使用者選單：Admin、Service 都顯示「帳號管理」。Service 的 Home 仍導回 Service Mode。
- `AppShell` 導航守衛：Service 不可進入 `menu`、`runIntelliPlex`、`runCustom`、`data`（記 `WRN-9015`）；帳號管理改為 Admin、Service 可進入。
- Service 登出前：沒有啟用中的 Admin 時記 `WRN-8012` 並提醒「登出前建議先到帳號管理指定 Admin」；只提醒不阻擋，之後的登出確認仍可取消。
- 新字串 5 個 key × 4 語系。
- 驗證：全新與升級 DB 初始化補入欄位、19 個新 key、事件代碼 8008–8013；以 DB 副本直接呼叫服務 53 項全數通過，新增 Service 部分 24 項：User 不可讀帳號清單、Service 可讀；可重設 User／Admin、不可重設自己／guest／Root；不可建立、停用、刪除、使用登出後轉移；Service 自己、鎖定、停用、已刪除不可設為 Admin；Admin 不可使用立即指定；立即指定後原 Admin（兩位）皆改為 User、Admin Role 只剩 1 個、清除待轉移、Service 角色不變；無 Admin 時 Service 可補上。
- 尚未驗證：模擬器畫面（Service 帳號管理按鈕、確認視窗、登出前提醒、導航守衛）。
- 未處理：Service 不可執行程式目前由導航守衛擋住，執行服務層（`IRunExecutionService`）未另做角色檢查；Root 角色尚未實作。

**補充（2026-12-28）：建立帳號與 Service 唯一性**

使用者確認：
- Service 帳號只有一組，username 為 `service`，不可更改登入用的 username。
- Service 自己的密碼在使用者選單「變更密碼」修改；帳號管理頁的設定密碼只針對非 Service 帳號。
- 建立帳號一律為 User；只能在帳號列表調整 Admin。目前登入者為 Service 時立即生效，否則（Admin）於登出後轉移；被調整為 Admin 的帳號下次登入即為 Admin。

實作：
- `CanServiceResetPasswordOf` 改為只限 User／Admin（RoleLevel 1、3），排除 Service 與 Root。
- `CreateUserAsync` 移除角色參數，新帳號固定為 User；保留名稱加入 `service`（忽略大小寫）。程式中本來就沒有修改 username 的功能。
- 新增帳號畫面移除 Operator／Admin 角色選擇。
- 驗證：DB 副本測試 57 項全數通過，新增 4 項：Service 不可設定其他 Service 帳號密碼、其他 Service 帳號不顯示設定密碼按鈕、不可建立名為 service 的帳號、新建帳號一律為 User。

## 進度更新（2026-12-28）：Root 帳號第一階段（FR-ROOT）

**使用者確認**
- Root 是獨立特殊帳號：username `root`、顯示名稱 `plexbio_root`，層級高於 Service，不等於 Admin Role，用於出廠前後最高級別維護。
- Root 密碼固定在資料庫中，日後由另外的維護管道變更；種子只存 BCrypt 雜湊，原始碼與文件不保存明碼（明碼由使用者另行保管）。
- 高權限密碼規則（16 碼以上等）只套用於 Root，由另外開發的工具處理，系統內不實作。
- Service 不可修改自己的 username；Root 可代為調整 Service 與其他帳號的 username，但必須有嚴謹的防誤操作措施；Root 不可修改自己的 username。
- Root 登入後沿用 Service Mode，再加 Root 功能。

**實作**
- `RoleLevel.Root = 4`；`UserSeed` 新增 Root（Id 98，`ForcePasswordChange = 0`），密碼以常數 `RootSeedPasswordHash`（BCrypt，work factor 12）直接寫入。種子依 Id + username 增量補入，既有機台啟動後自動建立。
- 更換種子密碼：`src/Tools/AccountTool`「[5] 產生密碼雜湊」（不需資料庫），把輸出貼到 `RootSeedPasswordHash`；只影響之後新建的 DB。
- `AccessControlService`：`IsRoot`、`IsMaintenanceRole`（Service／Root）、`TryDemandRoot`、`TryDemandMaintenanceRole`；`CanManageAccounts` 改為 Admin 或 Root。
- `AccountManagementService`：
  - 帳號清單排除 Root（FR-ROOT-005）。任何人都不可從帳號管理重設、停用、刪除、解鎖 Root。
  - Root 可建立帳號（一律 User）、停用／啟用、解鎖、刪除（Service 仍不可停用／刪除），可重設 User／Service／Admin 密碼，可立即指定 Admin；不使用登出後轉移。
  - `ChangeUsernameAsync`（僅 Root）：不可改 Root 自己、guest、local_operator、已刪除帳號；新名稱須符合格式、不可為保留名稱（Service 帳號改回 `service` 例外）、不可與既有帳號重複（忽略大小寫、含已刪除）。寫入前比對畫面上的目前名稱，防止資料過期改錯帳號。
  - 保留名稱加入 `root`。
- `AuthService.ChangePasswordAsync`：Root 回傳 `ROOT_PASSWORD_MANAGED`；使用者選單對 Root 隱藏「變更密碼」。
- 改名防誤操作（畫面）：`RenameAccountOverlay` 顯示目前名稱，新名稱輸入兩次須一致，按「下一步」由服務層預先檢查；最終確認視窗列出「舊名稱 → 新名稱」（Service 帳號另加提醒）；完成後記 `INF-8014`（Id 113，含 UserId、新舊名稱、操作者）。
- 帳號名稱不作為資料唯一識別碼：Data 以 `OperatorUserId`、權限以 User Id 判斷，改名不影響既有資料。
- 導航：Root 登入進 `ServiceModePage`；與 Service 相同，不可進主選單、IntelliPlex、Custom、Data。免登入模式的 Service Mode 入口也接受 Root。
- 新字串 13 個 key × 4 語系。
- 驗證：DB 副本測試 107 項全數通過，新增 48 項：全新與升級 DB 都有 Root 帳號，密碼雜湊可驗證種子密碼，字串與事件代碼已植入；Root 以種子密碼可登入；Admin、Service 的清單不含 Root，也不可改 Root；Root 的帳號管理權限；改名的各種拒絕情況、成功後 Id 不變且舊名稱無法登入、只改大小寫、Service 改名再改回；Root 不可在系統內變更密碼。

**尚未驗證**
- 模擬器畫面：Root 登入進 Service Mode、帳號管理按鈕、改名畫面與確認視窗。

**未處理（第二階段）**
- 依機台 UUID 產生 Service 密碼／帳號、出廠前系統自檢、Root 歷程查詢、檢視 Admin 的 Data／Log／Setting、Root 專用密碼規則與維護工具。
- Root 的登入、登出沿用既有事件紀錄，尚未另設 Root 專用的稽核查詢。

## 進度更新（2026-12-29）：帳號刪除權限、待選 Admin 取消、名稱重用（FR-ADM-001、FR-SVC）

**定案規則（使用者 2026-12-29）**
- 安裝初始階段產生的 `admin` 不是保留名稱。刪除後，使用者可重新建立同名帳號；DB 保留假刪除的原始帳號，新舊帳號必須能辨識區隔。
- 除特殊帳號外（guest、local_operator、system、service、root），已刪除帳號的名稱都可重新使用。
- 一般 User 不可刪除帳號；Admin、Service、Root 可刪除。
- Admin 指定待選 Admin 後、登出前若刪除該待選帳號：除了提示訊息之外，刪除後取消這次轉移，登出時不轉移。
- Service 可刪除目前的 Admin，也可建立帳號（一律 User）。
- 從未登入過的帳號，Service 不可設為 Admin。

**實作**
- User 新增欄位，由 `DatabaseInitializer` 以 ALTER TABLE 補上：
  - `AccountUid`：GUID，帳號唯一識別碼。啟動時為缺少的帳號補上，並建立唯一索引 `IX_User_AccountUid`。
  - `IsInstallationAdmin`：種子 Id 1 為 1；既有 DB 第一次加入此欄位時，將 Id 1 標記為 1。
- 帳號名稱唯一索引：`IX_User_Username` 重建為「忽略大小寫、`WHERE IsDeleted = 0`」的部分唯一索引，並移除舊的 `IX_User_Username_NoCase`。建立帳號與改名的重複檢查只比對未刪除帳號；登入原本就排除已刪除帳號。
- `AccessControlService.CanCreateOrDeleteAccounts`（Admin／Service／Root）、`TryDemandCreateOrDeleteAccounts`。
- `AccountManagementService`：
  - 保留名稱移除 `admin`。
  - `CreateUserAsync` 開放 Service，新帳號帶 `AccountUid`。
  - `DeleteUserAsync` 開放 Service：Service 只能刪 User 與 Admin（`CanServiceDelete`），不可刪 Service、Root、系統帳號、自己。
  - Service／Root 刪除目前的 Admin 不受「最後一位 Admin」限制；Admin 仍受限制。
  - 刪除 Admin 時清除所有待轉移；刪除待選 Admin 時清除其待轉移。
  - `AssignAdminByServiceAsync`：對象須曾登入過（`HasLoggedIn`，看 LastLoginAt），否則回傳 `ERROR_NEVER_LOGGED_IN`。此規則同樣適用 Root。
- 帳號管理頁：
  - 「新增帳號」對 Service 顯示；Service 多了刪除按鈕。
  - 刪除確認視窗依情況加註：刪除待選 Admin 會取消轉移；Service／Root 刪除目前的 Admin 後會暫時沒有 Admin。
  - Service／Root 選取帳號時，安裝初始 Admin 標示「安裝初始 Admin」。
  - 指定 Admin 時，若對象從未登入過，先提示不可指定。
  - 刪除事件 Log 加入 UserId、AccountUid、角色，以及轉移是否取消。
- 新增 4 個字串 key：ErrorNeverLoggedIn、DeletePendingAdminNote、DeleteAdminNote、InstallationAdminTag。
- 驗證：DB 副本測試 148 項全數通過，新增 39 項：
  - 全新與升級 DB 都有新欄位、旗標、AccountUid、部分唯一索引、新字串。
  - Service 可建立、刪除 User；不可刪除自己、Root、guest。
  - 從未登入過的帳號不可設為 Admin。
  - User 不可建立或刪除帳號。
  - Admin 刪除待選 Admin 後轉移取消、登出不轉移。
  - Service 刪除目前的 Admin，其待轉移一併取消。
  - 刪除安裝初始 admin 後可重新建立 `admin`：新舊帳號 Id、AccountUid、旗標都不同，以 admin 登入取得新帳號，DB 擋下兩個未刪除的同名帳號。
  - 已刪除帳號的名稱可用於改名。

- Service／Root 不看實驗 Data（使用者 2026-12-29 定案）：Root 是最後的保護手段，與 Service 接近但等級較高，密碼無法透過 UI 修改；兩者都不看實驗 Data，系統層級、Log 等仍可查看。服務層 `ScopeTestRecords` 對維護角色回傳空集合、`CanAccessRecord` 回傳 false（原本只靠導航守衛）。測試再加 3 項，共 151 項全數通過。
- 第二階段原規劃的「Root 檢視安裝 Admin 的 Data」因此取消；Log、系統設定的檢視仍保留。

**未處理**
- Data 列表的操作者篩選以帳號名稱顯示，同名的新舊帳號在 Admin 的畫面上可能無法區分。

## 進度更新（2026-12-29）：Root 第二階段 2A（FR-ROOT-006、FR-PWD-001）

**範圍（使用者 2026-12-29 確認）**
- Root 是最後的保護手段，不看實驗 Data；第二階段取消「Root 檢視 Admin 的 Data」。
- Service 初始密碼不由 UUID 推算，改為亂數產生、只顯示一次。
- 出廠自檢這一批不含硬體連線。

**實作**
- `RootMaintenanceService`：服務層一律 `TryDemandRoot`，已註冊 DI。
  - `GenerateServiceInitialPasswordAsync`：
    - 唯一的 Service 帳號產生 12 碼亂數密碼，DB 只存 BCrypt 雜湊。
    - `ForcePasswordChange = 1`；不設 5 分鐘期限，因為出廠到安裝之間會經過一段時間。
    - 解除鎖定並記錄 `factory_service_password_generated_at`。
    - 事件 INF-8015。
  - `RunFactorySelfCheckAsync`，唯讀，7 項：
    - Service 只有一組且已啟用。
    - 已產生 Service 初始密碼且尚未被變更。
    - Root 存在且已啟用。
    - 有一組啟用中的 Admin。回廠維修時原始 admin 可能已被刪除，所以不限定是安裝初始 Admin。
    - 已產生機台 UUID。
    - `seed_credentials.json` 已移除。
    - main／system_config／system_event／data 四個 DB 的 `PRAGMA quick_check` 結果都是 ok。
    - 事件 INF-8016。
  - `CompleteFactoryAsync`：
    - 重新自檢，全部通過才執行。
    - 未刪除的一般 User 改為假刪除。guest、local_operator、安裝初始 Admin 不刪；Admin、Service、Root 不受影響。
    - 清除待轉移。
    - 記錄 `factory_completed_at`、`factory_completed_by`、`factory_completed_uuid`。
    - 事件 INF-8017。
    - 可重複執行，例如回廠維修後再出廠。
  - `GetUsersToClearAsync`：預覽會刪除的帳號。
- `ServiceModePage`：
  - Root 登入時顯示機台 UUID、上次完成出廠時間，以及兩張功能卡片：「產生 Service 初始密碼」「出廠自檢」。
  - 自檢面板逐項顯示 ✅／❌ 與補充資訊，有「返回」「重新檢查」「完成出廠」三個按鈕。「完成出廠」要全部通過才能按，按下後再顯示確認視窗，內容含會刪除的帳號數。
  - Service 登入時畫面不變。
- 新增事件代碼 INF-8015～8017（Id 114～116，Category Maintenance）與 27 個 `RootMaint.*` 字串（4 語系）。
- 驗證：DB 副本測試 171 項全數通過，新增 20 項：
  - Service、Admin 不可使用 Root 維護功能。
  - 未產生初始密碼時自檢不通過，此時不可完成出廠。
  - 初始密碼為 12 碼、只存雜湊、須變更、無期限，Service 可用它登入。
  - Service 已變更密碼時，或種子密碼檔存在時，自檢不通過。
  - 損壞的 DB 檔被判定不通過。
  - 完成出廠後只刪一般 User，guest、local_operator、Admin、Service、Root 保留，出廠記錄寫入。
  - 可重複完成出廠。

**發現的問題**
- 開發機的 `Database/system_event.db` 已損壞：SQLite 回報 database disk image is malformed。最後修改時間 2026-12-28 16:02，早於這次的改動，所以自檢的資料庫完整性項目不會通過。git 中的版本（`d5672ff`）完好，但沒有之後的 Log；修復方式待使用者決定。

**未處理（2B）**
- Log 檢視頁（Service／Root，含每月封存）、Root 歷程查詢、系統設定的唯讀檢視。

## 進度更新（2026-12-29）：Root 第二階段 2B（FR-ROOT-005、FR-ROOT-006）
- 新增 `MaintenanceLogService`：
  - 系統事件紀錄查詢（Service／Root）：
    - 篩選條件：期間（今天／最近 7 天／最近 30 天／全部，或自選起迄日，結束日含當天）、帳號、等級、分類、關鍵字。
    - 帳號清單含已刪除帳號，方便追查。
    - 同時搜尋 active 的 `system_event.db` 與封存檔 `system_event_{期間}.db`（`Database/`、`Database_Backup/` 兩處）。封存檔唯讀開啟，讀不到的檔案略過並在畫面上列出。
    - active 與封存重複的事件只顯示一次。
    - 每次最多 500 筆（新到舊），超過時提示縮小範圍。
    - 關鍵字以參數查詢，`%`、`_` 視為一般字元。
  - Root 歷程（僅 Root）：Root 執行的事件（登入、登出、維護操作），以及以 Root 帳號名稱嘗試登入的紀錄。
  - Service 看不到 Root 歷程，帳號清單也不列 Root。Root 稽核紀錄只給 Root 看。
  - 系統設定唯讀檢視（Service／Root）：列出 `SystemSetting` 全部設定，不提供修改；鍵名含 password、secret、token、hash、credential 的值遮蔽為 `******`（目前沒有這類設定，屬防禦性處理）。
  - Admin、一般 User 呼叫時一律拒絕並記錄 WRN-9015。
- 畫面：
  - Service／Root 主畫面改為功能卡片。Service：📋 系統事件紀錄、⚙️ 系統設定；Root 另有 🔑 產生 Service 初始密碼、🏭 出廠自檢、🕵️ Root 歷程。Service 主畫面不再顯示「此頁面功能開發中」。
  - 事件紀錄畫面：上方篩選列（觸控尺寸），中間清單，點選一筆在下方顯示完整內容（Detail、例外、StackTrace、來源檔）。關鍵字以觸控鍵盤輸入。
  - 新增 `MaintLog.*` 33 個字串（4 語系）。
- 驗證：DB 副本測試 199 項全數通過，新增 28 項：
  - 權限：Admin 不可查詢事件紀錄、Root 歷程、系統設定；Service 不可查 Root 歷程。
  - Service 看不到 Root 的事件與以 root 名稱登入失敗的紀錄，但看得到其他名稱（如 rootx）的登入失敗。
  - 封存檔：Database/ 與 Database_Backup/ 都會搜尋，損壞的封存檔略過並回報，重複事件只出現一次。
  - 期間、帳號、等級、分類、關鍵字篩選；SQL 注入字串不影響查詢；超過 500 筆時截斷並標示。
  - 系統設定可完整檢視、密碼類值遮蔽。
- 測試中發現並修正：排除 Root 的條件在 UserId／Detail 為 NULL 時，SQL 的 `NOT NULL` 會把一般事件一起排除，改以 `COALESCE` 處理。

**開發機現況**
- `Database_Backup/` 的 `system_event_202605.db`、`system_event_202606.db` 沒有 SystemEvent 表，`202607`、`202608` 是空的；active 的 `system_event.db` 仍保有 2026-05 起的全部事件。事件紀錄畫面會把前兩個列為「無法讀取」。封存機制本身沒有在這次修改。
- 開發機的 `main.db`、`system_config.db` 已在實測時完成出廠（一般 User 已假刪除），DB 副本測試改用 git 版本的這兩個檔。

## 進度更新（2026-12-29）：事件封存修正、Service／Root 帳號管理入口改為卡片
**事件封存（`EventLogArchiveService`）**
- 追查結果：從 2026-06 起每月封存都失敗，但事件沒有遺失（都還在 active 的 `system_event.db`）。
  - 封存檔由 EF Migration 建立，表名仍是舊的 `ErrorDefinition`；active DB 啟動時會改名，封存流程沒有改名，寫入 `EventCodeDefinition` 時失敗，留下空殼檔。
  - 下次啟動看到檔案已存在就跳過並記為完成，空殼檔再被搬到 `Database_Backup/`。
  - 搬移時只搬 `.db`，`-wal`／`-shm` 留在 `Database/`，所以 202605、202606 的主檔連資料表都沒有。
  - 只封存「上一期」，App 一段時間沒開就會漏掉月份。
- 修正：
  - 建表改用與 active 共用的 `DatabaseInitializer.EnsureEventLogSchemaAsync`（Migration＋改名）。
  - 先寫暫存檔 `system_event_{期間}.tmp`，驗證筆數與來源相同、切回單一檔案模式後才改名為 `.db`；中斷留下的暫存檔下次啟動清除後重做。
  - 驗證通過才從 active 刪除，且只刪已封存的 Id；全部完成後才 VACUUM。
  - 每次啟動補做所有早於目前期間、尚未封存的期間；期間邊界依本機時間。
  - 同名封存檔已存在時改用 `_2`、`_3`，不覆蓋既有封存。
  - 某期失敗只記錄該期，其他期照常處理，且不更新 `last_archive_date`。
  - 備份搬移前先合併 WAL，若仍有 `-wal`／`-shm` 一併搬移。
- 已刪除開發機的空殼封存檔（`Database_Backup/system_event_202605～202608.db`）與孤立的 `-wal`／`-shm`，刪除前確認都沒有事件。
- 開發機下次啟動時，會把 2026-05～11 的事件從 active 移到月封存檔，再依備份排程搬到 `Database_Backup/`；系統事件紀錄畫面照樣查得到。

**帳號管理入口（使用者 2026-12-29 定案）**
- Service／Root 的帳號管理入口由右上角選單移到主畫面卡片（👥）。Service：👥📋⚙️；Root：🔑🏭👥／📋🕵️⚙️。
- Service／Root 的右上角選單不再有「帳號管理」與 HOME。
- 帳號管理頁對 Service／Root 在左上角顯示「返回」，與其他卡片畫面一致；Admin 維持原本的選單入口與 HOME。

**驗證**：DB 副本測試 219 項全數通過，新增封存 19 項（補做多個月份、失敗期間保留事件、月份邊界、封存檔含對照表、單一檔案、同名改用 _2、暫存檔清除、只刪已封存事件、重跑不重複、備份搬移不留 -wal／-shm、搬移後 Log 檢視仍查得到、每週／每季期間）與帳號管理卡片字串 1 項。

## 進度更新（2026-12-29）：清理 guest 免密碼登入殘留程式
- 結論：清理前已沒有任何管道能讓 guest 免密碼登入（`AuthService` 拒絕沒有密碼的帳號、登入清單排除、`guest_login_enabled` 已移除、帳號管理不能替 guest 設密碼），但殘留不少不會執行的程式。
- 依使用者決定，只刪程式，**guest（Id 99）、local_operator（Id 100）帳號保留在 DB**，仍是不可修改、不可刪除、不列入出廠清除的特殊帳號。
- 移除：
  - `AuthService.GetAllUsersWithGuestAsync`、`GetUserByUsernameAsync`（Guest 免密碼登入用，無人呼叫）。
  - `SessionService.IsGuestLogin`、`IsGuestMode`、`SetGuestSession`（免登入模式，無人呼叫），以及各頁面依此判斷的分支：
    - 右上角選單的 guest 精簡選單、免登入模式的「Service Mode」按鈕與其登入流程、「關閉」文字。
    - `AppShell` 的 Guest 導航阻擋、跳過強制改密碼、跳過閒置鎖定（閒置鎖定改為所有帳號一律適用）。
    - `MenuPage` 的 Guest 功能限制、`UsbSecurityService` 的 Guest USB 封鎖。
  - `EventLogExtensions` 中 GuestLogin、ServiceModeLogin、ExitServiceMode 的事件代碼對應，以及對應的 `ErrorCodes` 常數。
  - 不再使用的字串：`Login.GuestHint`、`UsbSecurity.GuestBlocked`、`UserMenu.ServiceMode`／`ServiceModeTitle`／`ServiceModeMessage`／`ServiceModeInsufficientRole`／`CloseApp`（既有 DB 的資料列保留，不影響）。
- 保留並更新說明：事件代碼 INF-9001～INF-9004、WRN-4019、INF-2004、INF-2005 的定義保留供舊紀錄對照，說明改為「（已停用）…」（啟動時依 Id 同步到既有 DB）；種子與 AccountTool 對 guest、local_operator 的說明改為「沒有密碼，無法登入」。
- 驗證：DB 副本測試 224 項全數通過，新增 5 項：guest 不輸密碼或輸入任意密碼都無法登入、local_operator 無法登入、兩個帳號仍保留、登入清單不含兩者、事件代碼說明已標為停用。

## 進度更新（2026-12-29）：種子密碼不再印到 Console
- 原本的問題（`SeedCredentialProvider`）：
  - **每次啟動**都呼叫：沒有 `seed_credentials.json` 時產生新的隨機密碼、寫入檔案、以框線把明碼印到 Console，初始化完再刪檔。既有 DB 根本用不到這些密碼，卻每次都在 Console 出現明碼、並短暫寫入明碼檔。
  - 每次啟動都對三組密碼跑 BCrypt（work factor 12），拖慢啟動。
  - `UserSeed` 在沒有設定雜湊函式時，會把 `PLACEHOLDER_<明碼>` 當成 PasswordHash 存進 DB。
  - 密碼檔缺少某帳號時，會用空字串的雜湊建立該帳號。
- 修正：
  - 延後載入：只有 main.db 需要補入 admin／service／operator 時，才讀密碼檔或產生密碼；平常啟動不產生密碼、不跑 BCrypt。
  - 沒有密碼檔時，隨機密碼只存在記憶體、雜湊後寫入 DB：不顯示、不寫檔、不寫 log。
  - 出廠仍可放 `seed_credentials.json` 指定密碼；缺少的帳號以隨機密碼補上；初始化後不論是否用到都覆寫並刪除。
  - Console 與 StartupLogger 只記錄密碼來源與帳號名稱。
  - `UserSeed.GetSeedData` 的雜湊函式改為必填，移除 PLACEHOLDER 備援；`DatabaseInitializer.PasswordHasher` 未設定時拒絕建立種子帳號。
- 全新安裝取得密碼的流程：Root 產生 Service 初始密碼 → Service 登入後在帳號管理重設 Admin 的密碼（operator 由 Admin 重設）。
- 驗證：DB 副本測試 234 項全數通過，新增 10 項（攔截 Console 輸出）：全新安裝沒有密碼框、不留密碼檔、三組帳號為 BCrypt 且空密碼無法通過、Console 只記錄帳號名稱；既有 DB 再次啟動不產生也不讀取密碼；有密碼檔時使用檔案密碼、Console 不含密碼、缺少的帳號以隨機密碼補上、初始化後刪檔；既有 DB 放了密碼檔時不改既有密碼且照樣刪檔。

## 進度更新（2026-12-29）：種子不再建立 guest、local_operator
- 使用者定案：種子與系統架構不再自動建立 guest（Id 99）、local_operator（Id 100）。`UserSeed` 已移除這兩筆。
- 全新安裝的種子帳號只剩 admin（1）、service（2）、operator（3）、root（98）。
- 既有 DB 中的這兩筆資料保留不動（先前定案：帳號保留在 DB）；App 端對它們的保護（保留名稱、不可修改／刪除、不列入出廠清除、不計入帳號上限、帳號列表不列 local_operator）繼續有效，新安裝沒有這兩個帳號時不受影響。guest、local_operator 仍是保留名稱，新安裝也不能建立同名帳號。
- Id 99、100 不再分配給其他種子帳號（避免與既有 DB 的舊資料衝突）。
- 驗證：DB 副本測試 236 項全數通過，新增 2 項：全新 DB 沒有 guest、local_operator（也沒有 Id 99、100）；既有 DB 的兩筆保留。

## 進度更新（2026-12-29）：種子也不再建立 operator
- 使用者定案：operator（Id 3）也不再自動建立。原因：它在出廠前自動建立、完成出廠時一定被假刪除，實際用不到；出廠自檢 7 項與完成出廠都不依賴它（沒有一般 User 時完成出廠照常執行，刪除 0 個）。
- 全新安裝的種子帳號只剩 **admin（1）、service（2）、root（98）**。
- `SeedCredentialProvider` 的種子密碼只剩 admin、service；`seed_credentials.json` 中若仍有 operator 會被忽略。
- 既有 DB 中的 operator 保留不動；Id 3、99、100 不再分配給其他種子帳號。
- 全新安裝取得密碼：Root 產生 Service 初始密碼 → Service 重設 Admin 密碼；一般 User 由 Admin 建立。
- 驗證：DB 副本測試 238 項全數通過（全新 DB 只有 admin、service、root 3 筆；既有 DB 的 operator、guest、local_operator 保留；全新安裝不建立 operator；密碼檔裡的 operator 被忽略）。

## 進度：移除 InitPage 與 init_wait_seconds（2026-12-29）

- 刪除 `Views/Pages/InitPage.xaml`／`.xaml.cs`：舊版免登入模式的倒數頁，AppShell 已無導向（`797fb5e` 起），且寫死 "TRIO"／"2026"／"v2026.1.0"。
- 移除 `SystemSettingService.InitWaitSeconds`；`SystemSettingSeed` 不再建立 `Auth.init_wait_seconds`（Id 7）。
- `DatabaseInitializer` 退役清單加入 `("Auth", "init_wait_seconds")`，既有 DB 的該列於啟動時刪除。Auth 分類至此已無任何設定。
- `src/Tools/DbMigrate` 為一次性舊版遷移工具，不修改。

## 進度：執行程式服務層角色檢查（2026-12-31）

- 新增 `Services/AccessControlledRunServices.cs`：
  - `AccessControlledRunExecutionService` 包住實際的 `IRunExecutionService`，`StartAsync` 前要求 Admin 或 User；Service、Root、未登入一律拒絕（WRN-9015 稽核 Log、拋出 `UnauthorizedAccessException`），內層不被呼叫。
  - 暫停／繼續／停止不檢查：停止屬安全動作，且實驗進行中鎖定畫面不允許換人登入。
  - `AccessControlledSavedProgramStore`：儲存程式限 Admin、User；讀取清單不檢查。
- `AccessControlService` 新增 `CanRunPrograms`、`DemandRunProgram`。
- DI 改為外層包檢查、內層為模擬實作；之後換成硬體實作只換內層，檢查保留。
- 使用者定案（2026-12-31）：Service 可執行 UV 除污，UV 不在本次限制範圍。
- 驗證：harness 新增 11 項（各角色開始實驗與儲存程式、內層未被呼叫、暫停／停止不受限、讀取不受限），共 253 項通過。
- UV 入口（使用者 2026-12-31 定案：Service 加 UV 卡片，Root 不提供）：
  - Service 主畫面新增「UV 消毒」卡片（`CardUv`），Root 隱藏。
  - UV 頁左上角新增「返回」（僅 Service，UV 執行中停用），回 Service 主畫面；從 Service 主畫面進入時與從主選單進入一樣重設為預設值。
  - 新字串 `ServiceMode.CardUvSub`（4 語系），字串種子共 561 組、無重複。

## 進度：實驗 Data 90 天自動刪除（2026-12-31，FR-DATA-001／002／004／005）

- 新增 `Services/DataRetentionService.cs`（使用者 2026-12-31 定案）：
  - 起算日：`TestRecord.StartTime` 的本地日期；產生日期 + 91 天當天起刪除（1/1 → 保留到 4/1，4/2 起刪除）。保存天數沿用 `SecurityPolicy.DataRetentionDays = 90`。
  - 永久保存：`main.db` 中 `IsInstallationAdmin = 1` 的帳號所執行的實驗不刪，依帳號判斷，不論日後轉移、降級或刪除。讀不到 main.db 時整批中止、不刪任何資料。
  - StartTime 無法解析的紀錄不刪，寫入 `WRN-1008`（含 RunId）。沒有操作者（OperatorUserId 為 null）的過期資料照常刪除。
  - 實體刪除：每批 500 筆，交易內依序刪除 SampleResult、ReportSnapshot、TestRecord；報告檔只刪 App 資料夾內的檔案（USB 等外部位置不動）；完成後 VACUUM。
  - 刪除紀錄：每批寫入 `INF-1007`（刪除筆數、RunId 清單、基準日）；失敗寫入 `WRN-1009`，下次檢查重試。
  - 時機：App 啟動時（事件封存之後）執行一次；之後每小時檢查，當天已完成就不再執行；實驗進行中跳過。
- 事件代碼：`INF-1007`、`WRN-1008`、`WRN-1009`（Category `Data`，Id 117–119）。
- 開發機影響（使用者同意）：`data.db` 的 2026 年 1 月測試資料在 App 下次啟動時刪除，admin（Id 1）的 14 筆與壞日期 1 筆保留；需要時從 git 還原 `Database/data.db`。
- 驗證：harness 新增 19 項（日期解析與邊界、實驗中跳過、main.db 異常中止、開發機副本刪除 23 筆、保護帳號降級／刪除後仍保留、子表與報告檔、VACUUM、重複執行、事件代碼植入），共 274 項通過。
- 未處理：事件 Log 的保存期限仍是封存（不刪除），與 SRS 的期限規則對齊另議。

## 進度：User 上限改為 Admin 計入（2026-12-31，FR-USR-001）

- 使用者定案：Admin 視為 User 的一部分，計入 100 組上限；Service、Root 獨立在外不計入（guest、local_operator 也不計）。
- `AccountManagementService.CountUsersAsync` 改為計算未刪除的 RoleLevel 1 與 3（含停用中）。
- 所有升降級都只在 User 與 Admin 之間互換（登出後轉移、Service 立即指定，接任者限一般 User），總數不變，因此 Admin 降級不會超過上限，不需另外檢查。
- 既有 DB 若已有 100 個 User 加 1 個 Admin（共 101），建立帳號會被拒，直到刪除到 100 以下。
- 驗證：harness 新增 6 項（計數範圍、達 100 拒絕建立、Service 指定 Admin 後仍為 100、降級後仍不可超過、刪除一個後可建立），共 280 項通過。

## 進度：使用者帳號規則重新整理（2026-12-31，使用者定案，與 SRS 衝突時以此為準）

1. **上限 100 組（99 User + 1 Admin）**：沿用 `6cc65b5` 的合計方式（User 與 Admin 合計 ≤ 100，Service、Root 不計入）；沒有 Admin 時可有 100 個 User，指定 Admin 後為 99 + 1（使用者選擇建議 (a)）。
2. **不能停用帳號，只能刪除**：
   - 移除 `AccountManagementService.SetActiveAsync`、`ErrorMaxAdmins` 與帳號管理頁的停用／啟用按鈕（Admin、Root 原本有）。
   - 登入失敗的鎖定與解鎖不受影響。
   - 既有已停用、未刪除的帳號維持停用（不能登入），清單標示停用，只能刪除（建議 (a)）。
3. **已刪除帳號**：
   - Admin 的帳號清單不出現、不計入上限（原本即如此）。
   - Service、Root 的帳號管理頁新增「已刪除帳號」區塊（灰色、刪除線、依刪除時間新到舊），點選後只顯示唯讀明細：帳號、顯示名稱、角色、帳號唯一識別碼、建立時間／建立者、刪除時間、刪除者、保存中的實驗紀錄。
   - 「90 天內資料」＝該帳號連動的實驗數據：只顯示統計（筆數、最近一筆日期），不顯示實驗內容，維持「Service、Root 不看實驗 Data」（建議 (a)）；安裝初始 Admin 另標示資料永久保存。
   - 新方法 `AccountManagementService.GetDeletedAccountsAsync`（僅維護角色，其他角色記 WRN-9015 並回傳空清單）。
   - 帳號紀錄在 main.db，不受 90 天自動刪除（data.db）與事件封存影響。被刪帳號的實驗資料仍依 90 天規則刪除。
4. **完成出廠時真正刪除**（自檢只檢查，實際刪除在完成出廠）：
   - 永久刪除使用中的一般 User（原本是假刪除）與先前已假刪除的帳號，連同這些帳號在 data.db 的實驗資料（Q5），完成後兩個 DB 都 VACUUM。
   - 不刪：安裝初始 Admin（含已被假刪除者，保留帳號列以維持資料永久保存）、Admin、Service、Root、舊版 guest／local_operator。
   - 帳號 Id 為 AUTOINCREMENT，被刪除的 Id 不會被新帳號重用。
   - 確認視窗改用新字串 `RootMaint.CompleteConfirmPurge`（使用中 User 數、已刪除帳號數、實驗資料筆數），完成訊息 `CompleteDonePurge`；舊 `CompleteConfirm`／`CompleteDone` 不再使用。
   - `DataRetentionService.DeleteTestRecordsAsync`、`TryDeleteOwnedFile` 改為共用的靜態方法。
- 新字串 11 組 × 4 語系。
- 驗證：harness 共 292 項通過（移除 4 項停用測試，新增已刪除帳號清單 10 項、完成出廠永久刪除與資料清除 6 項）。harness 改用 git 版本的 data.db（開發機 data.db 已於 12/31 14:11 App 啟動時依 90 天規則刪除 23 筆）。

## 進度：右上角選單變更顯示名稱（2026-12-31，使用者定案）

- 釐清：帳號管理的「變更帳號名稱」改的是 Username（僅 Root，`ChangeUsernameAsync`）；DisplayName 原本只在建立帳號時設定，之後無法變更。
- DisplayName 屬於個人使用：右上角選單新增「變更顯示名稱」，User、Admin、Service 可改**自己的**；Root 不提供（直接從 DB 更改）。
  - `AccountManagementService.ChangeOwnDisplayNameAsync`：只改登入者自己，成功後同步更新 Session 中的使用者（右上角立即顯示）；記錄 `INF-8018`（Id 120，含新舊名稱）。
  - `AccessControlService.CanChangeOwnDisplayName`／`TryDemandChangeOwnDisplayName`：Root、未登入拒絕並記 WRN-9015。
  - 規則：去除前後空白後 1–50 字（與建立帳號輸入框一致）、不可含控制字元、不可與目前相同；**可與他人相同**（登入用的是帳號名稱）。
  - 新 Overlay `ChangeDisplayNameOverlay`（掛在 AppShell，含觸控鍵盤），預先填入目前名稱。
- 順帶更新 `INF-8017` 說明為「永久刪除」（種子依 Id 同步）。新字串 10 組，共 581 組、無重複。
- 驗證：harness 新增 10 項，共 302 項通過。

## 進度：Admin 帳號管理入口改為主選單卡片（2026-12-31，使用者定案）

- Admin 的帳號管理入口由右上角頭像選單移到主選單中央區域的卡片，呈現方式比照 Service／Root 維護主畫面。
  - 主選單第二列：Admin 為 Setting｜UV 消毒｜帳號管理（三欄等寬）；User 維持 Setting｜UV 消毒（UV 橫跨兩欄），不顯示帳號管理卡片。
  - `MenuPage.ApplyRoleLayout()` 依角色切換，於 `RefreshUserDisplay` 呼叫（MenuPage 於登出時清除快取，換帳號會重建）。
  - 右上角選單移除「帳號管理」按鈕與分隔線（`UserMenuControl`）；Service／Root 原本就從維護主畫面卡片進入，不受影響。
  - 權限檢查不變：AppShell 導航守衛與 `AccessControlService` 服務層檢查照舊。
- 新字串 `Menu.AccountMgmt`、`Menu.AccountMgmtSub` 2 組 × 4 語系，共 583 組；舊 `UserMenu.AccountMgmt` 不再使用（保留於種子）。
- 驗證：建置 0 錯誤、4 個既有警告；harness 新增 2 項（fresh／upgrade 字串植入），共 304 項通過。
