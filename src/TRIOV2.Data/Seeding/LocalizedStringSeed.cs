using TRIO2026.Core.Entities;

namespace TRIO2026.Data.Seeding;

/// <summary>
/// 多語系字串種子資料
/// 
/// 語系代碼：
///   - en      英文（預設）
///   - zh-TW   繁體中文
///   - zh-CN   簡體中文
///   - ja      日語
///
/// Module 分類：
///   - Common   共用字串（OK、Cancel 等跨功能使用）
///   - UV       UV Decontamination 功能專用
///   - Login    登入功能（預留）
///   - Menu     主選單功能（預留）
///   - Error    通用錯誤訊息（預留）
///
/// 新增語系步驟：
///   1. 在此檔案新增對應 LanguageCode 的資料列
///   2. 重新執行 DbInitializer 或手動 INSERT
///   3. 在 SystemConfig 中設定 system.language 為新語系代碼
///
/// 製作者: Office of William
/// </summary>
public static class LocalizedStringSeed
{
    private static readonly string[] Languages = { "en", "zh-TW", "zh-CN", "ja" };

    public static List<LocalizedString> GetSeedData()
    {
        var seeds = new List<LocalizedString>();
        int id = 1;

        // ══════════════════════════════════════════
        // Common 模組 — 跨功能共用字串
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "Common", "OK",
            "OK", "確定", "确定", "OK"));
        seeds.AddRange(CreateGroup(ref id, "Common", "Cancel",
            "Cancel", "取消", "取消", "キャンセル"));
        seeds.AddRange(CreateGroup(ref id, "Common", "Confirm",
            "Confirm", "確認", "确认", "確認"));
        seeds.AddRange(CreateGroup(ref id, "Common", "Back",
            "Back", "返回", "返回", "戻る"));
        seeds.AddRange(CreateGroup(ref id, "Common", "Close",
            "Close", "關閉", "关闭", "閉じる"));
        seeds.AddRange(CreateGroup(ref id, "Common", "Ready",
            "● Ready", "● 就緒", "● 就绪", "● 準備完了"));
        seeds.AddRange(CreateGroup(ref id, "Common", "Yes",
            "Yes", "是", "是", "はい"));
        seeds.AddRange(CreateGroup(ref id, "Common", "No",
            "No", "否", "否", "いいえ"));

        // ══════════════════════════════════════════
        // UV 模組 — UV Decontamination 功能
        // ══════════════════════════════════════════

        // 頁面
        seeds.AddRange(CreateGroup(ref id, "UV", "Title",
            "UV Decontamination", "UV 消毒", "UV 消毒", "UV 除染"));
        seeds.AddRange(CreateGroup(ref id, "UV", "HomeTooltip",
            "Back to HOME", "返回主畫面", "返回主界面", "ホームに戻る"));

        // 按鈕
        seeds.AddRange(CreateGroup(ref id, "UV", "Start",
            "Start", "開始", "开始", "スタート"));
        seeds.AddRange(CreateGroup(ref id, "UV", "Stop",
            "Stop", "停止", "停止", "ストップ"));

        // 完成提示
        seeds.AddRange(CreateGroup(ref id, "UV", "CompleteTitle",
            "UV Decontamination", "UV 消毒", "UV 消毒", "UV 除染"));
        seeds.AddRange(CreateGroup(ref id, "UV", "CompleteMessage",
            "UV light is completed. Please back to HOME screen.",
            "UV 照射完成。請返回主畫面。",
            "UV 照射完成。请返回主界面。",
            "UV照射が完了しました。ホーム画面に戻ってください。"));

        // 停止確認
        seeds.AddRange(CreateGroup(ref id, "UV", "StopConfirmTitle",
            "Information", "提示", "提示", "情報"));
        seeds.AddRange(CreateGroup(ref id, "UV", "StopConfirmMessage",
            "Are you certain about stopping the UV light process?",
            "確定要停止 UV 照射嗎？",
            "确定要停止 UV 照射吗？",
            "UV照射を停止してもよろしいですか？"));

        // 門板警示
        seeds.AddRange(CreateGroup(ref id, "UV", "DoorErrorTitle",
            "Error!", "錯誤！", "错误！", "エラー！"));
        seeds.AddRange(CreateGroup(ref id, "UV", "DoorErrorMessage",
            "The door is open. Please close the door to proceed.",
            "門板已開啟，請關閉門板以繼續。",
            "门板已打开，请关闭门板以继续。",
            "ドアが開いています。続行するにはドアを閉じてください。"));
        seeds.AddRange(CreateGroup(ref id, "UV", "DoorNotClosed",
            "The door is not closed.", "門板尚未關閉", "门板尚未关闭", "ドアが閉まっていません"));

        // ══════════════════════════════════════════
        // UserMenu 模組 — 共用使用者選單
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "Home",
            "Home", "返回主畫面", "返回主界面", "ホーム"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "SwitchLanguage",
            "Switch Language", "切換語系", "切换语言", "言語切替"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "Logout",
            "Logout", "登出", "登出", "ログアウト"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "LogoutConfirmTitle",
            "Logout Confirmation", "登出確認", "登出确认", "ログアウト確認"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "LogoutConfirmMessage",
            "Do you want to logout?", "是否要登出系統？", "是否要登出系统？", "ログアウトしますか？"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "LogoutAndClose",
            "Logout & Close", "登出並關閉系統", "登出并关闭系统", "ログアウトして閉じる"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "CloseConfirmTitle",
            "Close Application", "關閉視窗", "关闭窗口", "アプリを閉じる"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "CloseConfirmMessage",
            "Do you want to close the application?",
            "是否要關閉應用程式？",
            "是否要关闭应用程序？",
            "アプリケーションを閉じますか？"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "InsufficientPermission",
            "Insufficient Permission", "權限不足", "权限不足", "権限不足"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "InsufficientPermissionMessage",
            "Your account does not have permission to close the application.\nService level or above is required.",
            "您的帳號權限不足，無法關閉應用程式。\n需要 Service 等級以上的權限。",
            "您的账号权限不足，无法关闭应用程序。\n需要 Service 等级以上的权限。",
            "アカウントの権限が不足しています。\nService レベル以上の権限が必要です。"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "AuthTitle",
            "Identity Verification", "身分驗證", "身份验证", "本人確認"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "AuthMessage",
            "Please enter your credentials to confirm close permission.",
            "請輸入帳號密碼以確認關閉權限。",
            "请输入账号密码以确认关闭权限。",
            "閉じる権限を確認するため、認証情報を入力してください。"));

        // ══════════════════════════════════════════
        // Login 模組 — 登入驗證錯誤訊息
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "Login", "UserNotFound",
            "Account not found", "帳號不存在", "账号不存在", "アカウントが見つかりません"));
        seeds.AddRange(CreateGroup(ref id, "Login", "WrongPassword",
            "Wrong password", "密碼錯誤", "密码错误", "パスワードが間違っています"));
        seeds.AddRange(CreateGroup(ref id, "Login", "AccountDisabled",
            "Account disabled", "帳號已停用", "账号已停用", "アカウントが無効です"));
        seeds.AddRange(CreateGroup(ref id, "Login", "AccountLocked",
            "Account locked, please try again later",
            "帳號已鎖定，請稍後再試",
            "账号已锁定，请稍后再试",
            "アカウントがロックされています。しばらくしてから再試行してください"));
        seeds.AddRange(CreateGroup(ref id, "Login", "AuthFailed",
            "Authentication failed", "驗證失敗", "验证失败", "認証に失敗しました"));

        // ══════════════════════════════════════════
        // Error 模組 — 錯誤提示視窗用
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "Error", "Title",
            "TRIO2026 Error", "TRIO2026 錯誤", "TRIO2026 错误", "TRIO2026 エラー"));
        seeds.AddRange(CreateGroup(ref id, "Error", "ReportHint",
            "Please report this Error ID to technical support.",
            "請將此 Error ID 提供給技術支援人員。",
            "请将此 Error ID 提供给技术支持人员。",
            "このエラーIDを技術サポートに報告してください。"));

        // 各 ErrorId 對應使用者訊息
        seeds.AddRange(CreateGroup(ref id, "Error", "ERR-1001",
            "An unexpected error occurred. Please restart the application.",
            "發生未預期的錯誤，請重新啟動應用程式。",
            "发生未预期的错误，请重新启动应用程序。",
            "予期しないエラーが発生しました。アプリケーションを再起動してください。"));
        seeds.AddRange(CreateGroup(ref id, "Error", "ERR-1002",
            "Database connection failed. Please restart the application.",
            "資料庫連線失敗，請重新啟動應用程式。",
            "数据库连接失败，请重新启动应用程序。",
            "データベース接続に失敗しました。アプリケーションを再起動してください。"));
        seeds.AddRange(CreateGroup(ref id, "Error", "ERR-3004",
            "Door opened during UV operation. Close the door to resume.",
            "UV 運行期間門板被開啟，請關閉門板以恢復。",
            "UV 运行期间门板被打开，请关闭门板以恢复。",
            "UV動作中にドアが開きました。ドアを閉じて再開してください。"));
        seeds.AddRange(CreateGroup(ref id, "Error", "ERR-3005",
            "UV lamp failed to start. Please contact maintenance.",
            "UV 燈管啟動失敗，請聯繫維護團隊。",
            "UV 灯管启动失败，请联系维护团队。",
            "UVランプの起動に失敗しました。メンテナンスに連絡してください。"));
        seeds.AddRange(CreateGroup(ref id, "Error", "ERR-9000",
            "An unknown error occurred. Please report the Error ID.",
            "發生未知錯誤，請回報 Error ID。",
            "发生未知错误，请回报 Error ID。",
            "不明なエラーが発生しました。エラーIDを報告してください。"));

        // ══════════════════════════════════════════
        // Menu 模組 — 主選單頁面
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "Menu", "IntelliPlex",
            "IntelliPlex", "IntelliPlex", "IntelliPlex", "IntelliPlex"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "IntelliPlexSub",
            "Program", "程式設定", "程序设置", "プログラム"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "Custom",
            "Custom", "自訂", "自定义", "カスタム"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "CustomSub",
            "Program", "程式設定", "程序设置", "プログラム"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "Data",
            "Data", "數據", "数据", "データ"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "DataSub",
            "History & Results", "歷史紀錄與結果", "历史记录与结果", "履歴と結果"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "Setting",
            "Setting", "設定", "设置", "設定"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "SettingSub",
            "System Config", "系統設定", "系统设置", "システム設定"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "UV",
            "UV", "UV", "UV", "UV"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "UVSub",
            "Decontamination", "消毒", "消毒", "除染"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "StatusReady",
            "● Ready", "● 就緒", "● 就绪", "● 準備完了"));
        // Menu：Admin 的帳號管理卡片（入口由右上角選單移到主選單；使用者 2026-12-31 定案）
        seeds.AddRange(CreateGroup(ref id, "Menu", "AccountMgmt",
            "Account Management", "帳號管理", "账号管理", "アカウント管理"));
        seeds.AddRange(CreateGroup(ref id, "Menu", "AccountMgmtSub",
            "Create and delete accounts, reset passwords, transfer Admin",
            "建立／刪除帳號、重設密碼、轉移 Admin",
            "创建／删除账号、重设密码、转移 Admin",
            "アカウントの作成・削除、パスワード再設定、Admin 移管"));

        // ══════════════════════════════════════════
        // UserMenu 模組 — Service Mode 切換
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "ExitServiceModeTitle",
            "Exit Service Mode", "退出 Service Mode", "退出 Service Mode", "サービスモード終了"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "ExitServiceModeMessage",
            "Do you want to exit Service Mode and return to normal operation?",
            "是否要退出 Service Mode 並返回一般操作模式？",
            "是否要退出 Service Mode 并返回一般操作模式？",
            "サービスモードを終了して通常操作に戻りますか？"));

        // ══════════════════════════════════════════
        // ServiceMode 模組 — Service Mode 頁面
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "Title",
            "Service Mode", "Service Mode", "Service Mode", "サービスモード"));
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "Placeholder",
            "This page is under development.", "此頁面功能開發中。", "此页面功能开发中。", "このページは開発中です。"));

        // ══════════════════════════════════════════
        // ServiceMode 模組 — 功能殼
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "MachineSetting",
            "Machine Setting", "機器設定", "机器设置", "マシン設定"));
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "FlowSetting",
            "Flow Setting", "流程設定", "流程设置", "フロー設定"));
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "Communication",
            "Communication", "通訊設定", "通讯设置", "通信設定"));
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "ResetAdminPassword",
            "Reset Admin Password", "重設管理者密碼", "重设管理者密码", "管理者パスワードリセット"));
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "ComingSoonTitle",
            "Under Development", "功能開發中", "功能开发中", "開発中"));
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "ComingSoonMessage",
            "This feature is under development. Stay tuned.",
            "此功能正在開發中，敬請期待。",
            "此功能正在开发中，敬请期待。",
            "この機能は開発中です。今しばらくお待ちください。"));

        // ══════════════════════════════════════════
        // UserMenu 模組 — 新增節點
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "ChangePassword",
            "Change Password", "變更密碼", "更改密码", "パスワード変更"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "AccountMgmt",
            "Account Management", "帳號管理", "账号管理", "アカウント管理"));

        // ══════════════════════════════════════════
        // NumericKeypad 模組 — 動態數字鍵盤
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "NumericKeypad", "Title",
            "Enter Password", "輸入密碼", "输入密码", "パスワード入力"));
        seeds.AddRange(CreateGroup(ref id, "NumericKeypad", "Confirm",
            "✓ Confirm", "✓ 確認", "✓ 确认", "✓ 確認"));
        seeds.AddRange(CreateGroup(ref id, "NumericKeypad", "Cancel",
            "✕ Cancel", "✕ 取消", "✕ 取消", "✕ キャンセル"));

        // ══════════════════════════════════════════
        // TouchKeyboard 模組 — 觸控全鍵盤
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "TouchKeyboard", "TitleAccount",
            "Enter Username", "輸入帳號", "输入账号", "ユーザー名入力"));
        seeds.AddRange(CreateGroup(ref id, "TouchKeyboard", "TitlePassword",
            "Enter Password", "輸入密碼", "输入密码", "パスワード入力"));
        seeds.AddRange(CreateGroup(ref id, "TouchKeyboard", "Confirm",
            "OK", "確認", "确认", "確認"));
        seeds.AddRange(CreateGroup(ref id, "TouchKeyboard", "Space",
            "Space", "空白", "空格", "スペース"));
        seeds.AddRange(CreateGroup(ref id, "TouchKeyboard", "Clear",
            "Clear", "清除", "清除", "クリア"));

        // ══════════════════════════════════════════
        // AccountMgmt 模組 — 帳號管理頁面
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "Title",
            "Account Management", "帳號管理", "账号管理", "アカウント管理"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "AddAccount",
            "+ Add Account", "+ 新增帳號", "+ 新增账号", "+ アカウント追加"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SelectPrompt",
            "Select an account to manage", "請選擇帳號以進行操作", "请选择账号以进行操作", "管理するアカウントを選択"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "Disable",
            "Disable Account", "停用帳號", "停用账号", "アカウント無効化"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "Enable",
            "Enable Account", "啟用帳號", "启用账号", "アカウント有効化"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "Delete",
            "Delete Account", "刪除帳號", "删除账号", "アカウント削除"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "Lock",
            "Lock Account", "鎖定帳號", "锁定账号", "アカウントロック"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "Unlock",
            "Unlock Account", "解鎖帳號", "解锁账号", "アカウントロック解除"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ResetPassword",
            "Reset Password", "重設密碼", "重设密码", "パスワードリセット"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangePassword",
            "Change Password", "變更密碼", "更改密码", "パスワード変更"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ViewDetails",
            "View Details", "檢視詳細資料", "查看详细资料", "詳細を表示"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "BackToOps",
            "Back to Operations", "返回操作", "返回操作", "操作に戻る"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "StatusActive",
            "Active", "啟用", "启用", "有効"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "StatusDisabled",
            "Disabled", "已停用", "已停用", "無効"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "StatusLocked",
            "Locked", "已鎖定", "已锁定", "ロック中"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "StatusDeleted",
            "Deleted", "已刪除", "已删除", "削除済み"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "RoleOperator",
            "Operator", "操作員", "操作员", "オペレーター"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "RoleService",
            "Service", "服務工程師", "服务工程师", "サービスエンジニア"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "RoleAdmin",
            "Admin", "管理員", "管理员", "管理者"));

        // 帳號管理 — 對話框訊息
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TempPasswordTitle",
            "Temporary Password", "臨時密碼", "临时密码", "一時パスワード"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TempPasswordNote",
            "Please provide this to the user. They will be required to change it on first login.",
            "請將此密碼提供給使用者。首次登入後系統將強制要求變更密碼。",
            "请将此密码提供给用户。首次登录后系统将强制要求更改密码。",
            "このパスワードをユーザーに提供してください。初回ログイン時にパスワード変更が要求されます。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ConfirmDelete",
            "Are you sure you want to delete this account? This action cannot be undone.",
            "確定要刪除此帳號？此操作無法復原。",
            "确定要删除此账号？此操作无法恢复。",
            "このアカウントを削除しますか？この操作は元に戻せません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ConfirmDisable",
            "Are you sure you want to disable this account?",
            "確定要停用此帳號？",
            "确定要停用此账号？",
            "このアカウントを無効にしますか？"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ConfirmEnable",
            "Are you sure you want to enable this account?",
            "確定要啟用此帳號？",
            "确定要启用此账号？",
            "このアカウントを有効にしますか？"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ConfirmLock",
            "Locking the account will prevent the user from logging in until manually unlocked.",
            "鎖定後該使用者將無法登入，直到手動解鎖為止。",
            "锁定后该用户将无法登录，直到手动解锁为止。",
            "アカウントをロックすると、手動でロック解除するまでユーザーはログインできません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ConfirmResetPassword",
            "Are you sure you want to reset the password for this account?",
            "確定要重設此帳號的密碼？",
            "确定要重设此账号的密码？",
            "このアカウントのパスワードをリセットしますか？"));

        // 帳號管理 — 錯誤訊息
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorSelf",
            "Cannot perform this action on your own account.",
            "無法對自己的帳號執行此操作。",
            "无法对自己的账号执行此操作。",
            "自分のアカウントに対してこの操作は実行できません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorLastAdmin",
            "Cannot remove the last active admin account.",
            "無法移除最後一個啟用的管理員帳號。",
            "无法移除最后一个启用的管理员账号。",
            "最後の有効な管理者アカウントを削除できません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "UsernameExists",
            "Username already exists.",
            "帳號名稱已存在。",
            "账号名称已存在。",
            "ユーザー名は既に存在します。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "InvalidUsername",
            "Username must be 3-20 alphanumeric characters or underscores.",
            "帳號名稱須為 3~20 個英數字或底線。",
            "账号名称须为 3~20 个英数字或下划线。",
            "ユーザー名は3～20文字の英数字またはアンダースコアである必要があります。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ReservedUsername",
            "This username is reserved for the system and cannot be used.",
            "此帳號名稱為系統保留，無法使用。",
            "此账号名称为系统保留，无法使用。",
            "このユーザー名はシステム予約済みのため使用できません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SuccessCreated",
            "Account created successfully.",
            "帳號建立成功。",
            "账号创建成功。",
            "アカウントが正常に作成されました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SuccessDeleted",
            "Account deleted successfully.",
            "帳號已刪除。",
            "账号已删除。",
            "アカウントが削除されました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SuccessDisabled",
            "Account disabled successfully.",
            "帳號已停用。",
            "账号已停用。",
            "アカウントが無効化されました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SuccessEnabled",
            "Account enabled successfully.",
            "帳號已啟用。",
            "账号已启用。",
            "アカウントが有効化されました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SuccessLocked",
            "Account locked successfully.",
            "帳號已鎖定。",
            "账号已锁定。",
            "アカウントがロックされました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SuccessUnlocked",
            "Account unlocked successfully.",
            "帳號已解鎖。",
            "账号已解锁。",
            "アカウントのロックが解除されました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "SuccessPasswordReset",
            "Password has been reset.",
            "密碼已重設。",
            "密码已重设。",
            "パスワードがリセットされました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorServiceDelete",
            "Service accounts cannot be deleted from the UI.",
            "Service 帳號無法從介面刪除。",
            "Service 账号无法从界面删除。",
            "サービスアカウントはUIから削除できません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorSystemAccount",
            "This is a system account and cannot be modified or deleted.",
            "此為系統帳號，無法修改或刪除。",
            "此为系统账号，无法修改或删除。",
            "これはシステムアカウントのため変更・削除できません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorServiceAdd",
            "Service accounts are managed by IT/DB directly.",
            "Service 帳號由 IT/DB 直接管理。",
            "Service 账号由 IT/DB 直接管理。",
            "サービスアカウントはIT/DBで直接管理されます。"));

        // 帳號管理 — 新增帳號 Overlay
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "CreateTitle",
            "Create Account", "新增帳號", "新增账号", "アカウント作成"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "LabelUsername",
            "Username", "帳號名稱", "账号名称", "ユーザー名"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "LabelDisplayName",
            "Display Name", "顯示名稱", "显示名称", "表示名"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "LabelRole",
            "Role", "角色", "角色", "ロール"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ServiceNotice",
            "Service accounts are managed by Plexbio directly.",
            "ℹ️ Service 帳號由 Plexbio 直接管理",
            "ℹ️ Service 账号由 Plexbio 直接管理",
            "ℹ️ サービスアカウントはPlexbioで直接管理"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "InitPasswordNotice",
            "Initial password will be generated and displayed once.",
            "初始密碼由系統隨機產生並顯示一次。",
            "初始密码由系统随机生成并显示一次。",
            "初期パスワードはシステムが自動生成し、一度だけ表示されます。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "CreateButton",
            "Create", "建立", "创建", "作成"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TempPasswordCopied",
            "I have recorded, close", "我已記錄，關閉", "我已记录，关闭", "記録しました、閉じる"));

        // 帳號管理 — 檢視詳細資料欄位標籤
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailUsername",
            "Username", "帳號名稱", "账号名称", "ユーザー名"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailDisplayName",
            "Display Name", "顯示名稱", "显示名称", "表示名"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailRole",
            "Role Level", "角色等級", "角色等级", "ロールレベル"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailStatus",
            "Status", "狀態", "状态", "ステータス"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailEmployeeId",
            "Employee ID", "員工編號", "员工编号", "従業員ID"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailDepartment",
            "Department", "部門", "部门", "部門"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailEmail",
            "Email", "電子郵件", "电子邮件", "メール"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailLastLogin",
            "Last Login", "最後登入", "最后登录", "最終ログイン"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailPasswordChanged",
            "Password Changed", "密碼變更時間", "密码更改时间", "パスワード変更日時"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailForceChange",
            "Force Password Change", "強制變更密碼", "强制更改密码", "パスワード変更を強制"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailLockedUntil",
            "Locked Until", "鎖定至", "锁定至", "ロック期限"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailFailedCount",
            "Failed Login Count", "失敗次數", "失败次数", "ログイン失敗回数"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailCreated",
            "Created", "建立時間", "创建时间", "作成日時"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailCreatedBy",
            "Created By", "建立者", "创建者", "作成者"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailNotes",
            "Notes", "備註", "备注", "備考"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "NotLocked",
            "Not Locked", "未鎖定", "未锁定", "ロックなし"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "None",
            "None", "無", "无", "なし"));

        // ══════════════════════════════════════════
        // Login 模組 — 登入頁錯誤訊息
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "Login", "InvalidCredentials",
            "Invalid username or password.",
            "帳號或密碼錯誤。",
            "账号或密码错误。",
            "ユーザー名またはパスワードが正しくありません。"));
        // Login.AccountDisabled／AccountLocked 已於前段定義；重複的 key 會使全新 DB 建立失敗
        seeds.AddRange(CreateGroup(ref id, "Login", "SystemError",
            "System error",
            "系統錯誤",
            "系统错误",
            "システムエラー"));
        seeds.AddRange(CreateGroup(ref id, "Login", "Username",
            "Username", "帳號", "账号", "ユーザー名"));
        seeds.AddRange(CreateGroup(ref id, "Login", "Password",
            "Password", "密碼", "密码", "パスワード"));
        seeds.AddRange(CreateGroup(ref id, "Login", "RememberPassword",
            "Remember Password", "記住密碼", "记住密码", "パスワードを記憶"));
        seeds.AddRange(CreateGroup(ref id, "Login", "Submit",
            "Login", "登　入", "登　录", "ログイン"));
        seeds.AddRange(CreateGroup(ref id, "Login", "Close",
            "Close Application", "關閉應用程式", "关闭应用程序", "アプリを閉じる"));

        // ══════════════════════════════════════════
        // Lock 模組 — 鎖定畫面
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "Lock", "Title",
            "Screen Locked", "螢幕已鎖定", "屏幕已锁定", "画面ロック中"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "Subtitle",
            "Enter password to unlock", "請輸入密碼解鎖", "请输入密码解锁", "パスワードを入力してロック解除"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "LockedAt",
            "Locked at {0}", "鎖定時間：{0}", "锁定时间：{0}", "ロック時刻：{0}"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "Unlock",
            "Unlock", "解鎖", "解锁", "ロック解除"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "SwitchUser",
            "Admin Override", "Admin 介入", "Admin 介入", "管理者介入"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "InvalidPassword",
            "Incorrect password.", "密碼錯誤。", "密码错误。", "パスワードが正しくありません。"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "TimeoutWarning",
            "Locking in {0}s...", "{0} 秒後鎖定...", "{0} 秒后锁定...", "{0}秒後にロック..."));
        seeds.AddRange(CreateGroup(ref id, "Lock", "WorkStatus",
            "In Progress", "進行中", "进行中", "実行中"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "CountdownLabel",
            "Lock in {0}", "{0} 後鎖定", "{0} 后锁定", "{0}後にロック"));

        // Lock 模組 — Admin 介入
        seeds.AddRange(CreateGroup(ref id, "Lock", "AdminUsernamePrompt",
            "Enter Admin Username", "請輸入管理員帳號", "请输入管理员账号", "管理者アカウントを入力"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "AdminPasswordPrompt",
            "Enter Admin Password", "請輸入管理員密碼", "请输入管理员密码", "管理者パスワードを入力"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "AdminAuthFailed",
            "Authentication failed.", "驗證失敗。", "验证失败。", "認証に失敗しました。"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "AdminInsufficientRole",
            "Admin privileges required.", "需要管理員權限。", "需要管理员权限。", "管理者権限が必要です。"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "ConfirmLogoutTitle",
            "Force Logout Warning", "強制登出警告", "强制登出警告", "強制ログアウト警告"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "ConfirmLogoutMessage",
            "You are about to force logout the current user.\nThe device may still be running tasks.\nPlease ensure all operations are safe before proceeding.",
            "即將強制登出目前使用者。\n設備可能仍在運行中。\n請確認所有操作安全後再繼續。",
            "即将强制登出当前用户。\n设备可能仍在运行中。\n请确认所有操作安全后再继续。",
            "現在のユーザーを強制ログアウトします。\nデバイスがまだ稼働中の可能性があります。\nすべての操作が安全であることを確認してから続行してください。"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "ConfirmLogoutButton",
            "Confirm Logout", "確認登出", "确认登出", "ログアウト確認"));

        // ══════════════════════════════════════════
        // PasswordUI 模組 — 密碼變更 Overlay
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "Title",
            "Change Password", "變更密碼", "更改密码", "パスワード変更"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "Subtitle",
            "Please enter a new password to complete the change.",
            "請輸入新密碼以完成變更。",
            "请输入新密码以完成更改。",
            "新しいパスワードを入力して変更を完了してください。"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "ForceSubtitle",
            "You must change your password before proceeding.",
            "您必須先變更密碼才能繼續操作。",
            "您必须先更改密码才能继续操作。",
            "続行する前にパスワードを変更する必要があります。"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "CurrentPassword",
            "Current Password", "當前密碼", "当前密码", "現在のパスワード"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "NewPassword",
            "New Password", "新密碼", "新密码", "新しいパスワード"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "ConfirmPassword",
            "Confirm Password", "確認密碼", "确认密码", "パスワード確認"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "Submit",
            "Change Password", "確認變更", "确认更改", "パスワード変更"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "PasswordMismatch",
            "Passwords do not match.",
            "兩次密碼不一致。",
            "两次密码不一致。",
            "パスワードが一致しません。"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "SamePassword",
            "New password cannot be the same as current password.",
            "新密碼不可與當前密碼相同。",
            "新密码不可与当前密码相同。",
            "新しいパスワードは現在のパスワードと同じにできません。"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "SuccessTitle",
            "Password Changed", "密碼已變更", "密码已更改", "パスワード変更完了"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "SuccessMessage",
            "Your password has been updated successfully.",
            "密碼已成功更新。",
            "密码已成功更新。",
            "パスワードが正常に更新されました。"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "ForceSuccessMessage",
            "Password changed. Please log in again with your new password.",
            "密碼已變更，請以新密碼重新登入。",
            "密码已更改，请以新密码重新登录。",
            "パスワードが変更されました。新しいパスワードで再ログインしてください。"));

        // PasswordUI — 即時驗證規則提示
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleMinLength",
            "At least {0} characters", "至少 {0} 碼", "至少 {0} 位", "最低{0}文字"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleMaxLength",
            "No more than {0} characters", "不超過 {0} 碼", "不超过 {0} 位", "{0}文字以内"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleRequireMixed",
            "Contains letters and numbers", "包含英文字母與數字", "包含英文字母与数字", "英字と数字を含む"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleRequireUpper",
            "Contains uppercase letter", "包含大寫字母", "包含大写字母", "大文字を含む"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleRequireLower",
            "Contains lowercase letter", "包含小寫字母", "包含小写字母", "小文字を含む"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleRequireDigit",
            "Contains a number", "包含數字", "包含数字", "数字を含む"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleRequireSpecial",
            "Contains special character", "包含特殊符號", "包含特殊符号", "特殊文字を含む"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "WrongCurrentPassword",
            "Current password is incorrect.",
            "當前密碼錯誤。",
            "当前密码错误。",
            "現在のパスワードが正しくありません。"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "PasswordEmpty",
            "Password cannot be empty.",
            "密碼不可為空。",
            "密码不能为空。",
            "パスワードを入力してください。"));
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "BCryptLimit",
            "Password must not exceed 72 characters.",
            "密碼不可超過 72 個字元。",
            "密码不能超过 72 个字符。",
            "パスワードは72文字以内で入力してください。"));

        // ══════════════════════════════════════════
        // UsbSecurity 模組 — USB 資安專碟專用
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatTitle",
            "USB Dedicated Drive", "USB 專碟專用", "USB 专碟专用", "USB 専用ドライブ"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatDetected",
            "Removable USB drive detected ({0})",
            "偵測到 USB 隨身碟 ({0})",
            "检测到 USB 随身碟 ({0})",
            "USB リムーバブルドライブを検出 ({0})"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatWarning",
            "To ensure information security, a quick format will be performed.\nThis operation will erase all data on the drive.",
            "為確保資訊安全，即將執行快速格式化。\n此操作將清除隨身碟上所有資料。",
            "为确保信息安全，即将执行快速格式化。\n此操作将清除随身碟上所有数据。",
            "情報セキュリティのため、クイックフォーマットを実行します。\nこの操作によりドライブ上のすべてのデータが消去されます。"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatVolumeInfo",
            "Volume: {0} ({1})", "磁碟區: {0} ({1})", "卷: {0} ({1})", "ボリューム: {0} ({1})"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatExecute",
            "Format", "執行格式化", "执行格式化", "フォーマット実行"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatCountdown",
            "Available in {0}s", "{0} 秒後啟用", "{0} 秒后启用", "{0}秒後に有効"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatSuccess",
            "Quick format completed successfully.", "快速格式化完成。", "快速格式化完成。", "クイックフォーマットが完了しました。"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatFailed",
            "Quick format failed. The drive may be write-protected or damaged.",
            "快速格式化失敗。隨身碟可能有寫入保護或損壞。",
            "快速格式化失败。随身碟可能有写入保护或损坏。",
            "クイックフォーマットに失敗しました。ドライブが書き込み保護されているか、破損している可能性があります。"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "FormatBlockedNotRemovable",
            "This drive is not a removable USB disk. Format operation blocked.",
            "此磁碟非可卸除式 USB 隨身碟，已阻擋格式化操作。",
            "此磁盘非可移除式 USB 随身碟，已阻止格式化操作。",
            "このドライブはリムーバブル USB ディスクではありません。フォーマットをブロックしました。"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "ScanThreatDetected",
            "Threat detected: {0}", "偵測到風險檔案: {0}", "检测到风险文件: {0}", "脅威を検出: {0}"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "ScanSuspicious",
            "Suspicious file: {0}", "可疑檔案: {0}", "可疑文件: {0}", "不審なファイル: {0}"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "DeviceQueued",
            "Another USB is being processed. This device is queued.",
            "另一個 USB 正在處理中，此裝置已排入佇列等待。",
            "另一个 USB 正在处理中，此设备已排入队列等待。",
            "別の USB が処理中です。このデバイスはキューに追加されました。"));

        // ══════════════════════════════════════════
        // Data 模組 — 數據紀錄頁面
        // ══════════════════════════════════════════

        // 清單頁 — 標題與導覽
        seeds.AddRange(CreateGroup(ref id, "Data", "PageTitle",
            "Data Records", "數據紀錄", "数据记录", "データ記録"));
        seeds.AddRange(CreateGroup(ref id, "Data", "NoRecords",
            "No Records Found", "尚無紀錄", "暂无记录", "記録がありません"));

        // 清單頁 — 篩選
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterMy",
            "My Records", "我的紀錄", "我的记录", "自分の記録"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterAll",
            "All Records", "全部紀錄", "全部记录", "すべての記録"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterByUser",
            "By Operator", "依操作員", "按操作员", "オペレーター別"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDateRange",
            "Date Range", "日期範圍", "日期范围", "日付範囲"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterReportType",
            "Report Type", "報告類型", "报告类型", "レポート種別"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterStatus",
            "Status", "狀態", "状态", "ステータス"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterProgram",
            "Program", "萃取程式", "萃取程序", "プログラム"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterAllOption",
            "All", "全部", "全部", "すべて"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterApply",
            "Apply", "套用", "应用", "適用"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterReset",
            "Reset", "重設", "重置", "リセット"));

        // 清單頁 — 進階篩選面板
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterTitle",
            "Advanced Filter", "進階篩選", "高级筛选", "高度フィルタ"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDateFrom",
            "Start Date", "開始日期", "开始日期", "開始日"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDateTo",
            "End Date", "結束日期", "结束日期", "終了日"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterType",
            "Report Type", "資料類型", "资料类型", "タイプ"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterTypeIPlex",
            "IPlex", "IPlex", "IPlex", "IPlex"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterTypeQPlex",
            "QPlex", "QPlex", "QPlex", "QPlex"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDateToday",
            "Today", "今日", "今日", "今日"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDate7D",
            "7 Days", "近 7 日", "近 7 日", "7日"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDate30D",
            "30 Days", "近 30 日", "近 30 日", "30日"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDate3M",
            "3 Months", "近 3 月", "近 3 月", "3ヶ月"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterDateCustom",
            "Custom Range", "自訂範圍", "自定范围", "カスタム"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterOperatorAll",
            "All Operators", "全部操作員", "全部操作员", "すべて"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterActive",
            "Advanced Active", "進階篩選中", "高级筛选中", "フィルタ中"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FilterSelectedCount",
            "{0} Selected", "已選 {0} 位", "已选 {0} 位", "{0}名選択"));

        // 清單頁 — 卡片資訊
        seeds.AddRange(CreateGroup(ref id, "Data", "Samples",
            "samples", "個樣本", "个样本", "サンプル"));
        seeds.AddRange(CreateGroup(ref id, "Data", "StatusCompleted",
            "Completed", "完成", "完成", "完了"));
        seeds.AddRange(CreateGroup(ref id, "Data", "StatusError",
            "Error", "錯誤", "错误", "エラー"));
        seeds.AddRange(CreateGroup(ref id, "Data", "StatusAborted",
            "Aborted", "已中止", "已中止", "中止"));

        // 清單頁 — 多選與下載
        seeds.AddRange(CreateGroup(ref id, "Data", "Select",
            "Select", "選取", "选取", "選択"));
        seeds.AddRange(CreateGroup(ref id, "Data", "CancelSelect",
            "Cancel", "取消選取", "取消选取", "選択解除"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DownloadSelected",
            "Download Selected ({0})", "下載選取項目 ({0})", "下载选取项目 ({0})", "選択をダウンロード ({0})"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DownloadConfirm",
            "Download {0} records?", "確認下載 {0} 筆紀錄？", "确认下载 {0} 笔记录？", "{0}件の記録をダウンロードしますか？"));

        // 清單頁 — 版面配置
        seeds.AddRange(CreateGroup(ref id, "Data", "LayoutCard",
            "Card", "卡片", "卡片", "カード"));
        seeds.AddRange(CreateGroup(ref id, "Data", "LayoutCompact",
            "Compact", "緊湊", "紧凑", "コンパクト"));
        seeds.AddRange(CreateGroup(ref id, "Data", "LayoutTable",
            "Table", "表格", "表格", "テーブル"));

        // 清單頁 — 表格表頭
        seeds.AddRange(CreateGroup(ref id, "Data", "HeaderDate",
            "Date", "日期", "日期", "日付"));
        seeds.AddRange(CreateGroup(ref id, "Data", "HeaderType",
            "Type", "類型", "类型", "タイプ"));
        seeds.AddRange(CreateGroup(ref id, "Data", "HeaderSamples",
            "Samples", "樣本", "样本", "サンプル"));
        seeds.AddRange(CreateGroup(ref id, "Data", "HeaderStatus",
            "Status", "狀態", "状态", "ステータス"));
        seeds.AddRange(CreateGroup(ref id, "Data", "HeaderOperator",
            "Operator", "操作員", "操作员", "オペレーター"));

        // 詳情頁
        seeds.AddRange(CreateGroup(ref id, "Data", "DetailTitle",
            "Report Detail", "報告詳情", "报告详情", "レポート詳細"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DetailSetting",
            "Experiment Settings", "實驗設定", "实验设定", "実験設定"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DetailResults",
            "Sample Results", "樣本結果", "样本结果", "サンプル結果"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DetailAudit",
            "Audit Trail", "操作紀錄", "操作记录", "操作履歴"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DetailDownload",
            "Download", "下載", "下载", "ダウンロード"));

        // USB 選擇器
        seeds.AddRange(CreateGroup(ref id, "Data", "UsbSelect",
            "Select USB Drive", "選擇目標 USB 隨身碟", "选择目标 USB 随身碟", "USB ドライブを選択"));
        seeds.AddRange(CreateGroup(ref id, "Data", "UsbNone",
            "Please insert USB drive", "請插入 USB 隨身碟", "请插入 USB 随身碟", "USB ドライブを挿入してください"));

        // 下載流程
        seeds.AddRange(CreateGroup(ref id, "Data", "UsbPreparing",
            "Preparing USB...", "準備 USB 中...", "准备 USB 中...", "USB 準備中..."));
        seeds.AddRange(CreateGroup(ref id, "Data", "Exporting",
            "Exporting...", "匯出中...", "导出中...", "エクスポート中..."));
        seeds.AddRange(CreateGroup(ref id, "Data", "ExportingCurrent",
            "Generating: {0}", "正在產生: {0}", "正在生成: {0}", "生成中: {0}"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DownloadDone",
            "Download Complete", "下載完成", "下载完成", "ダウンロード完了"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DownloadDoneMsg",
            "Exported {0} reports to {1}", "已匯出 {0} 筆報告至 {1}", "已导出 {0} 笔报告至 {1}", "{0}件のレポートを{1}にエクスポートしました"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DownloadFail",
            "Download Failed", "下載失敗", "下载失败", "ダウンロード失敗"));
        seeds.AddRange(CreateGroup(ref id, "Data", "DownloadFailSpace",
            "Insufficient USB space.\nRequired: {0} / Available: {1}",
            "USB 空間不足。\n需要: {0} / 可用: {1}",
            "USB 空间不足。\n需要: {0} / 可用: {1}",
            "USB 容量不足。\n必要: {0} / 空き: {1}"));
        seeds.AddRange(CreateGroup(ref id, "Data", "CyberBlocked",
            "Security Check Failed", "安全檢查未通過", "安全检查未通过", "セキュリティチェック失敗"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FormatSkipped",
            "USB empty, format skipped", "USB 為空，略過格式化", "USB 为空，跳过格式化", "USB が空のため、フォーマットをスキップ"));
        seeds.AddRange(CreateGroup(ref id, "Data", "FormatConfirm",
            "USB has existing content. Format will erase all data.\nProceed?",
            "USB 有既有內容，格式化後將清除所有資料。\n確定繼續？",
            "USB 有既有内容，格式化后将清除所有数据。\n确定继续？",
            "USB に既存データがあります。フォーマットするとすべてのデータが消去されます。\n続行しますか？"));
        seeds.AddRange(CreateGroup(ref id, "Data", "UsbRemoved",
            "USB removed during export", "USB 已在匯出過程中移除", "USB 已在导出过程中移除", "エクスポート中に USB が取り外されました"));
        seeds.AddRange(CreateGroup(ref id, "Data", "UsbRemovedMsg",
            "Completed: {0} / {1}\nInterrupted at: {2}",
            "已完成: {0} / {1} 筆\n中斷於: {2}",
            "已完成: {0} / {1} 笔\n中断于: {2}",
            "完了: {0} / {1}\n中断: {2}"));

        // USB 安全性 — 讀取背景檢查中止
        seeds.AddRange(CreateGroup(ref id, "Data", "UsbReadBlocked",
            "Security Check: This device contains potentially unsafe files and cannot be read.",
            "安全檢查：此裝置含有潛在風險檔案，已中止讀取。",
            "安全检查：此设备含有潜在风险文件，已中止读取。",
            "セキュリティチェック：このデバイスに危険なファイルが含まれているため、読み取りを中止しました。"));

        // USB 安全性 — 寫出前強制格式化提示
        seeds.AddRange(CreateGroup(ref id, "Data", "FormatRequired",
            "Security policy requires formatting this USB drive before writing.\nAll existing data will be erased. Proceed?",
            "安全政策要求寫入前必須格式化此 USB 裝置，\n現有資料將全部清除。確定繼續？",
            "安全策略要求写入前必须格式化此 USB 设备，\n现有数据将全部清除。确定继续？",
            "セキュリティポリシーにより、書き込み前に USB デバイスをフォーマットする必要があります。\nすべてのデータが消去されます。続行しますか？"));

        // USB Format Prompt
        seeds.AddRange(CreateGroup(ref id, "Data", "CancelFormat",
            "Skip Formatting", "取消格式化", "取消格式化", "フォーマットをキャンセル"));
        seeds.AddRange(CreateGroup(ref id, "Data", "ConfirmFormat",
            "Format", "確認格式化", "确认格式化", "フォーマットの確認"));
        seeds.AddRange(CreateGroup(ref id, "Data", "CancelDownload",
            "Cancel Download", "取消下載", "取消下载", "ダウンロードをキャンセル"));

        // USB Read Background Check — 阻擋模式
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "ReadCheckBlocked.Title",
            "Security Alert", "安全性警告", "安全性警告", "セキュリティ警告"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "ReadCheckBlocked",
            "This USB drive contains potentially dangerous files.\nAccess has been blocked for security reasons.",
            "此 USB 隨身碟包含潛在危險檔案，\n基於安全考量已阻擋後續操作。",
            "此 USB 随身碟包含潜在危险文件，\n基于安全考量已阻挡后续操作。",
            "この USB ドライブには危険なファイルが含まれています。\nセキュリティ上の理由でアクセスがブロックされました。"));

        // USB Read Background Check — 提示模式
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "ReadCheckWarning.Title",
            "Security Notice", "安全性提醒", "安全性提醒", "セキュリティ通知"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "ReadCheckWarning",
            "This USB drive contains files that may pose a security risk.\nPlease confirm you have been notified of this warning.",
            "此 USB 隨身碟可能包含有安全風險的檔案，\n請確認已收到此安全提醒。",
            "此 USB 随身碟可能包含有安全风险的文件，\n请确认已收到此安全提醒。",
            "この USB ドライブにはセキュリティリスクのあるファイルが含まれている可能性があります。\nこの警告を確認してください。"));
        seeds.AddRange(CreateGroup(ref id, "UsbSecurity", "ReadCheckAcknowledged",
            "I Understand", "我已了解", "我已了解", "了解しました"));

        // ══════════════════════════════════════════
        // Run 模組 — IntelliPlex／Custom 實驗流程（ref_doc 線框圖 05–24）
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "Common", "Next",
            "Next", "下一步", "下一步", "次へ"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Title.IntelliPlex",
            "IntelliPlex Program", "IntelliPlex 程式", "IntelliPlex 程序", "IntelliPlex プログラム"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Title.Custom",
            "Custom Program", "自訂程式", "自定义程序", "カスタムプログラム"));
        seeds.AddRange(CreateGroup(ref id, "Run", "StepProgress",
            "Step {0} / {1}", "步驟 {0} / {1}", "步骤 {0} / {1}", "ステップ {0} / {1}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hepa",
            "HEPA", "HEPA", "HEPA", "HEPA"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Cooling",
            "Cooling", "冷卻", "冷却", "冷却"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Home",
            "Home", "首頁", "首页", "ホーム"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Start",
            "Start", "開始", "开始", "開始"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Done",
            "Done", "完成", "完成", "完了"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Placeholder",
            "This step is under development.", "此步驟開發中。", "此步骤开发中。", "このステップは開発中です。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "HomeConfirm.Title",
            "Return to Home", "回到首頁", "回到首页", "ホームに戻る"));
        seeds.AddRange(CreateGroup(ref id, "Run", "HomeConfirm.Message",
            "Returning to the Home screen will clear all current settings.\nAre you sure you want to continue?",
            "回到首頁會清除目前所有設定。\n確定要繼續嗎？",
            "回到首页会清除目前所有设置。\n确定要继续吗？",
            "ホーム画面に戻ると現在の設定はすべて消去されます。\n続行しますか？"));
        seeds.AddRange(CreateGroup(ref id, "Run", "HardwareFailed",
            "{0} could not be switched. Please check the instrument.",
            "{0} 切換失敗，請檢查儀器。",
            "{0} 切换失败，请检查仪器。",
            "{0} を切り替えられませんでした。装置を確認してください。"));

        // 步驟標題（對應線框圖畫面）
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.ScanKit",
            "Scan Kit QR Code", "掃描套組 QR Code", "扫描套组 QR Code", "キット QR コードのスキャン"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.SampleEntry",
            "Sample Entry", "樣本登錄", "样本登录", "サンプル登録"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.SampleConfirm",
            "Sample ID Confirmation", "樣本 ID 確認", "样本 ID 确认", "サンプル ID の確認"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.BufferVolume",
            "Buffer Volume Reminder", "緩衝液用量提醒", "缓冲液用量提醒", "バッファー量の確認"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.PlacementHint",
            "Placement Hint", "擺放提示", "摆放提示", "配置ガイド"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.ProgramInfo",
            "Program Information", "程式資訊確認", "程序信息确认", "プログラム情報"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.DeepTube",
            "Deep Tube Setting", "液位檢查設定", "液位检查设置", "液面検査の設定"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.AutoCheck",
            "Auto-Check for Each Station", "各站自動檢查", "各站自动检查", "各ステーション自動チェック"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.Inspection",
            "Inspection Result", "檢查結果", "检查结果", "検査結果"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.Running",
            "Running", "執行中", "执行中", "実行中"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.SavedPrograms",
            "Saved Program List", "已存程式", "已存程序", "保存済みプログラム"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.PcrPlateSetup",
            "PCR Plate Setup", "PCR 盤設定", "PCR 板设置", "PCR プレート設定"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.CustomAssay",
            "Custom Assay Assignment", "自訂流程設定", "自定义流程设置", "カスタムアッセイ設定"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Step.PlateLayout",
            "PCR Plate Layout", "PCR 盤排列", "PCR 板排列", "PCR プレート配置"));

        // 05 掃描套組 QR code
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.Scan",
            "Scan QR Code", "掃描 QR Code", "扫描 QR Code", "QR コードをスキャン"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.Scanning",
            "Scanning…", "掃描中…", "扫描中…", "スキャン中…"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.Scanned",
            "Scanned: {0}", "已掃描：{0}", "已扫描：{0}", "スキャン済み：{0}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.ScanFailed",
            "No QR code was read. Please try again.", "沒有讀到 QR code，請再掃描一次。",
            "没有读到 QR code，请再扫描一次。", "QR コードを読み取れませんでした。もう一度スキャンしてください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.UnknownCode",
            "Unrecognized kit QR code: {0}", "無法辨識的套組 QR code：{0}",
            "无法辨识的套组 QR code：{0}", "認識できないキット QR コード：{0}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.DetectionFull",
            "Up to 2 detection kits. Deselect one first.", "檢測套組最多 2 個，請先取消一個。",
            "检测套组最多 2 个，请先取消一个。", "検出キットは最大 2 つです。先に 1 つ解除してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.Extraction",
            "IntelliPrep Extraction Kit", "萃取套組", "萃取套组", "抽出キット"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.ExtractionHint",
            "Select 1", "選 1 個", "选 1 个", "1 つ選択"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.Detection",
            "IntelliPlex Detection Kit", "檢測套組", "检测套组", "検出キット"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.DetectionCount",
            "Up to {1} ({0} selected)", "最多 {1} 個（已選 {0}）", "最多 {1} 个（已选 {0}）", "最大 {1} つ（{0} 選択中）"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.Lot",
            "Lot {0}", "批號 {0}", "批号 {0}", "ロット {0}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "ScanKit.AutoHepa",
            "HEPA turns on automatically", "選取後自動開啟 HEPA", "选取后自动开启 HEPA", "選択すると HEPA が自動でオン"));

        // 06 樣本登錄／07 單一樣本視窗
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.PcrPlateId",
            "PCR Plate ID", "PCR 盤 ID", "PCR 板 ID", "PCR プレート ID"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.Scan",
            "Scan", "掃描", "扫描", "スキャン"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.Clear",
            "Clear", "清除", "清除", "クリア"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.Delete",
            "Delete", "刪除", "删除", "削除"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.ManualScan",
            "Manual scan", "手動掃描", "手动扫描", "手動スキャン"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.HintQuick",
            "Tap a strip to add or remove a sample.", "點試劑條加入或移除樣本。",
            "点试剂条加入或移除样本。", "ストリップをタップしてサンプルを追加／削除します。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.HintManual",
            "Tap a strip to enter its Sample ID and Elution ID.", "點試劑條輸入 Sample ID 與 Elution ID。",
            "点试剂条输入 Sample ID 与 Elution ID。", "ストリップをタップして Sample ID と Elution ID を入力します。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.SelectedCount",
            "{0} / {1} samples", "已選 {0} / {1} 個樣本", "已选 {0} / {1} 个样本", "{0} / {1} サンプル"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.MaxReached",
            "Up to {0} samples for this program.", "此程式最多 {0} 個樣本。",
            "此程序最多 {0} 个样本。", "このプログラムは最大 {0} サンプルです。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.EditorTitle",
            "Sample {0}", "樣本 {0}", "样本 {0}", "サンプル {0}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.SampleId",
            "Sample ID", "Sample ID", "Sample ID", "Sample ID"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.ElutionId",
            "Elution tube ID", "Elution tube ID", "Elution tube ID", "Elution tube ID"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.ElutionScanOnly",
            "  (scan only)", "（僅可掃描）", "（仅可扫描）", "（スキャンのみ）"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.Remove",
            "Remove sample", "移除樣本", "移除样本", "サンプルを削除"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.DuplicateId",
            "{0} is already used by another sample.", "{0} 已用於其他樣本。",
            "{0} 已用于其他样本。", "{0} は別のサンプルで使用されています。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.BackWarning.Title",
            "Warning", "警告", "警告", "警告"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.BackWarning.Message",
            "Returning to the previous screen will erase all sample information.\nDo you want to proceed?",
            "返回上一步會清除所有樣本資料。\n確定要繼續嗎？",
            "返回上一步会清除所有样本资料。\n确定要继续吗？",
            "前の画面に戻るとすべてのサンプル情報が消去されます。\n続行しますか？"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.DeselectWarning.Title",
            "Warning", "警告", "警告", "警告"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Sample.DeselectWarning.Message",
            "Deselecting the sample will erase all scanned ID information.\nDo you want to proceed?",
            "取消選取此樣本會清除已掃描的 ID。\n確定要繼續嗎？",
            "取消选取此样本会清除已扫描的 ID。\n确定要继续吗？",
            "このサンプルの選択を解除すると、スキャン済みの ID が消去されます。\n続行しますか？"));

        // 07.2 樣本 ID 確認
        seeds.AddRange(CreateGroup(ref id, "Run", "Confirm.Position",
            "Position", "位置", "位置", "位置"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Confirm.SampleCount",
            "{0} samples · tap a row to see full IDs", "共 {0} 個樣本・點一列查看完整 ID",
            "共 {0} 个样本・点一列查看完整 ID", "{0} サンプル・行をタップすると ID 全体を表示"));

        // 08 緩衝液用量提醒
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.Instruction",
            "Prepare the respective volume for each required buffer as instructed.",
            "請依下列用量準備各項緩衝液。", "请依下列用量准备各项缓冲液。", "以下の量に従って各バッファーを準備してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.Quantification",
            "Quantification", "定量", "定量", "定量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.BroadRange",
            "Broad Range (BR)", "Broad Range（BR）", "Broad Range（BR）", "Broad Range（BR）"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.HighSensitivity",
            "High Sensitivity (HS)", "High Sensitivity（HS）", "High Sensitivity（HS）", "High Sensitivity（HS）"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.Reagent",
            "Reagent", "試劑", "试剂", "試薬"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.Volume",
            "Volume", "用量", "用量", "容量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.Summary",
            "This run", "本次設定", "本次设置", "今回の設定"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.SampleCount",
            "{0} samples", "{0} 個樣本", "{0} 个样本", "{0} サンプル"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.On",
            "On", "開啟", "开启", "オン"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.Off",
            "Off", "關閉", "关闭", "オフ"));

        // ── 09 擺放提示／10～10.5 逐項提示 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Skip",
            "Skip", "略過", "跳过", "スキップ"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Overview",
            "Place each item in its area. Tap Next for step-by-step hints, or Skip if already placed.",
            "請將各項耗材放到對應區塊。按「下一步」逐項查看提示；已放好可按「略過」。",
            "请将各项耗材放到对应区块。按“下一步”逐项查看提示；已放好可按“跳过”。",
            "各消耗品を対応するエリアに配置してください。「次へ」で順番にガイドを表示、配置済みなら「スキップ」。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Zone.ExtractionStrip",
            "Extraction Strip", "萃取條", "提取条", "抽出ストリップ"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Zone.ExtractionReagent",
            "Extraction Reagent", "萃取試劑", "提取试剂", "抽出試薬"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Zone.Quantitation",
            "Quantitation", "定量", "定量", "定量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Zone.Tips",
            "96 Filtered Tips", "96 濾芯吸頭", "96 滤芯吸头", "96 フィルターチップ"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Zone.PcrReagents",
            "PCR Reagents", "PCR 試劑", "PCR 试剂", "PCR 試薬"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Zone.PcrPlate",
            "PCR Plate", "PCR 盤", "PCR 板", "PCR プレート"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.ExtractionStrip",
            "Place {0} extraction strips in order of odd number.",
            "依奇數順序放置 {0} 條萃取條。",
            "按奇数顺序放置 {0} 条提取条。",
            "抽出ストリップ {0} 本を奇数順に配置してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.OddOrder",
            "Place in order of odd number.", "依奇數順序放置。", "按奇数顺序放置。", "奇数順に配置してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Quantitation",
            "Place the quantification reagents and assay tubes.",
            "放置定量試劑與檢測管。",
            "放置定量试剂与检测管。",
            "定量試薬とアッセイチューブを配置してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Tips",
            "Place a full rack of 96 filtered tips.",
            "放置一整盒 96 濾芯吸頭。",
            "放置一整盒 96 滤芯吸头。",
            "96 フィルターチップをラックごと配置してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.PcrReagents",
            "Place your PCR reagents as shown.",
            "依下圖位置放置 PCR 試劑。",
            "按下图位置放置 PCR 试剂。",
            "図の位置に PCR 試薬を配置してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.PcrPlate",
            "Place the PCR plate.", "放置 PCR 盤。", "放置 PCR 板。", "PCR プレートを配置してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.PcrPlateId",
            "Place PCR plate {0}.", "放置 PCR 盤 {0}。", "放置 PCR 板 {0}。", "PCR プレート {0} を配置してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Hint.Column",
            "Column {0}", "第 {0} 行", "第 {0} 列", "{0} 列目"));

        // ── 11 程式資訊確認 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Check",
            "Check", "檢查", "检查", "チェック"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Info.ExtractionVolume",
            "Extraction Sample Volume", "萃取樣本體積", "提取样本体积", "抽出サンプル量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Info.ElutionVolume",
            "Elution Volume", "溶出體積", "洗脱体积", "溶出量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Info.QuantificationVolume",
            "Volume per sample", "每個樣本用量", "每个样本用量", "サンプルあたりの量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Info.Samples",
            "Samples", "樣本數", "样本数", "サンプル数"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Info.PcrPlate",
            "PCR Plate ID", "PCR 盤 ID", "PCR 板 ID", "PCR プレート ID"));

        // ── 12 液位檢查設定 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "DeepTube.Instruction",
            "Select the areas that need a liquid level check, then tap Check.",
            "請選擇需要液位檢查的區域，再按「檢查」。",
            "请选择需要液位检查的区域，再按“检查”。",
            "液面検査を行うエリアを選択し、「チェック」を押してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "DeepTube.Items",
            "Inspection Item", "檢查項目", "检查项目", "検査項目"));
        seeds.AddRange(CreateGroup(ref id, "Run", "DeepTube.Quantification",
            "Quantification Area", "定量區", "定量区", "定量エリア"));
        seeds.AddRange(CreateGroup(ref id, "Run", "DeepTube.SampleRack",
            "Sample Rack Area", "樣本架區", "样本架区", "サンプルラックエリア"));
        seeds.AddRange(CreateGroup(ref id, "Run", "DeepTube.PcrReagent",
            "PCR Reagent Area", "PCR 試劑區", "PCR 试剂区", "PCR 試薬エリア"));
        seeds.AddRange(CreateGroup(ref id, "Run", "DeepTube.NoneSelected",
            "No area selected: the liquid level check will be skipped. Consumable placement is still checked.",
            "未選擇任何區域：將略過液位檢查，仍會檢查耗材是否放置。",
            "未选择任何区域：将跳过液位检查，仍会检查耗材是否放置。",
            "エリア未選択：液面検査はスキップされます。消耗品の配置チェックは行われます。"));

        // ── 13 各站自動檢查 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Rescan",
            "Rescan", "重新檢查", "重新检查", "再チェック"));
        seeds.AddRange(CreateGroup(ref id, "Run", "AutoCheck.Checking",
            "Checking consumable placement… {0} / {1}",
            "正在檢查耗材放置… {0} / {1}",
            "正在检查耗材放置… {0} / {1}",
            "消耗品の配置を確認中… {0} / {1}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "AutoCheck.AllPlaced",
            "All consumables are in place. Tap Next to continue.",
            "所有耗材皆已放置，請按「下一步」繼續。",
            "所有耗材皆已放置，请按“下一步”继续。",
            "すべての消耗品が配置されています。「次へ」を押してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "AutoCheck.Missing",
            "{0} station(s) not placed. Place the consumables, then tap Rescan.",
            "有 {0} 站未放置耗材，請放好後按「重新檢查」。",
            "有 {0} 站未放置耗材，请放好后按“重新检查”。",
            "{0} か所に消耗品が配置されていません。配置後「再チェック」を押してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "AutoCheck.State.Pending",
            "Waiting", "待檢查", "待检查", "待機中"));
        seeds.AddRange(CreateGroup(ref id, "Run", "AutoCheck.State.Checking",
            "Checking", "檢查中", "检查中", "確認中"));
        seeds.AddRange(CreateGroup(ref id, "Run", "AutoCheck.State.Placed",
            "Placed", "已放置", "已放置", "配置済み"));
        seeds.AddRange(CreateGroup(ref id, "Run", "AutoCheck.State.Missing",
            "Not placed", "未放置", "未放置", "未配置"));

        // ── 14 檢查結果／14.1 補 tip ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.AllPass",
            "All pass", "全部通過", "全部通过", "すべて合格"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.Incorrect",
            "Incorrect: {0}", "液位不正確：{0}", "液位不正确：{0}", "液面異常：{0}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.RemainingRxn",
            "Remaining PCR rxn: {0} times", "剩餘 PCR 反應：{0} 次", "剩余 PCR 反应：{0} 次", "残り PCR 反応：{0} 回"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.Skipped",
            "No area was selected in Deep Tube Setting. The liquid level check was skipped.",
            "液位檢查設定未選擇任何區域，已略過液位檢查。",
            "液位检查设置未选择任何区域，已跳过液位检查。",
            "液面検査の設定でエリアが選択されていないため、液面検査をスキップしました。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.CheckError",
            "Check failed. Please try again.", "檢查失敗，請再試一次。", "检查失败，请再试一次。", "チェックに失敗しました。もう一度お試しください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.Tips",
            "Available {0} / Required {1}", "可用 {0} 支／需要 {1} 支", "可用 {0} 支／需要 {1} 支", "使用可能 {0} 本／必要 {1} 本"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.TipsCounting",
            "Counting tips…", "正在計算吸頭…", "正在计算吸头…", "チップを数えています…"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.TipsShort",
            "Not enough tips for this run. You will be asked to refill when you tap Start.",
            "吸頭不足以完成本次實驗，按「開始」後會提示補充。",
            "吸头不足以完成本次实验，按“开始”后会提示补充。",
            "今回の実験にはチップが不足しています。「開始」を押すと補充の案内が表示されます。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.FailTitle",
            "Liquid level check", "液位檢查", "液位检查", "液面検査"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.FailMessage",
            "Some positions failed the liquid level check. Start anyway?",
            "部分位置液位不正確，仍要開始嗎？",
            "部分位置液位不正确，仍要开始吗？",
            "一部の位置で液面が異常です。このまま開始しますか？"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.RefillTitle",
            "Please fill the filtered tips", "請補滿濾芯吸頭", "请补满滤芯吸头", "フィルターチップを補充してください"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.RefillMessage",
            "Refill the tip rack, then tap Check. All stations will be checked again before the run starts.",
            "請補滿吸頭盒後按「檢查」。開始前會再檢查一次所有站的耗材。",
            "请补满吸头盒后按“检查”。开始前会再检查一次所有站的耗材。",
            "チップラックを補充して「チェック」を押してください。開始前にすべてのステーションを再確認します。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Inspection.StillShort",
            "Still not enough tips. Please refill and tap Check again.",
            "吸頭仍不足，請補滿後再按「檢查」。",
            "吸头仍不足，请补满后再按“检查”。",
            "まだチップが不足しています。補充して再度「チェック」を押してください。"));

        // ── 15 執行中／15.1 暫停／15.2 完成 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Pause",
            "Pause", "暫停", "暂停", "一時停止"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Resume",
            "Resume", "繼續", "继续", "再開"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Stop",
            "Stop", "停止", "停止", "停止"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Stage.Extraction",
            "Extraction", "萃取", "提取", "抽出"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Stage.Quantification",
            "Quantification", "定量", "定量", "定量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Stage.PcrSetup",
            "PCR Setup", "PCR 配置", "PCR 配置", "PCR セットアップ"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.StageDone",
            "Done", "完成", "完成", "完了"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.StageStopped",
            "Stopped", "已停止", "已停止", "停止済み"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Remaining",
            "Remaining Time", "剩餘時間", "剩余时间", "残り時間"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Pausing",
            "Awaits until the instrument operation is fully paused",
            "等待儀器動作完全暫停",
            "等待仪器动作完全暂停",
            "装置の動作が完全に停止するまでお待ちください"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Paused",
            "Paused. Tap Resume to continue.", "已暫停，按「繼續」恢復執行。", "已暂停，按“继续”恢复执行。",
            "一時停止中です。「再開」で続行します。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Stopping",
            "Stopping…", "正在停止…", "正在停止…", "停止しています…"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.StopTitle",
            "Stop the run", "停止實驗", "停止实验", "実験の停止"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.StopMessage",
            "Stopping cannot be undone and the run cannot be resumed. Stop now?",
            "停止後無法復原，也無法繼續這次實驗。確定要停止嗎？",
            "停止后无法复原，也无法继续这次实验。确定要停止吗？",
            "停止すると元に戻せず、実験を再開できません。停止しますか？"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Completed",
            "Process Completed!", "流程完成！", "流程完成！", "処理が完了しました！"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.Stopped",
            "Run stopped", "實驗已停止", "实验已停止", "実験を停止しました"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Running.DoneHint",
            "Tap Done to turn off Cooling and HEPA and return to the main menu.",
            "按「完成」會關閉冷卻與 HEPA 並回到主畫面。",
            "按“完成”会关闭冷却与 HEPA 并回到主画面。",
            "「完了」を押すと冷却と HEPA をオフにしてメインメニューに戻ります。"));

        // ── 18 已儲存程式清單 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Saved.Instruction",
            "Select a saved program to load its settings, or tap Next to create a new program. Sample entry is not saved.",
            "選擇已儲存的程式以帶入設定，或直接按「下一步」建立新程式。樣本登錄資料不會儲存。",
            "选择已保存的程序以带入设置，或直接按“下一步”建立新程序。样本登录数据不会保存。",
            "保存済みプログラムを選んで設定を読み込むか、「次へ」で新しいプログラムを作成します。サンプル登録は保存されません。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Saved.Slot",
            "Saved Program {0}", "已儲存程式 {0}", "已保存程序 {0}", "保存プログラム {0}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Saved.Empty",
            "Empty", "（空）", "（空）", "（空き）"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Saved.SavedAt",
            "Saved {0}", "儲存於 {0}", "保存于 {0}", "保存日時 {0}"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Saved.Selected",
            "Selected: {0}. Its settings will be filled in on the next pages for you to confirm.",
            "已選擇：{0}，後續頁面會帶入其設定，請逐頁確認。",
            "已选择：{0}，后续页面会带入其设置，请逐页确认。",
            "選択中：{0}。次の画面以降に設定が反映されます。各画面で確認してください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Saved.NewProgram",
            "No program selected: a new program will be created.",
            "未選擇程式：將建立新程式。",
            "未选择程序：将建立新程序。",
            "プログラム未選択：新しいプログラムを作成します。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Saved.LoadFailed",
            "Could not load saved programs. You can still create a new program.",
            "無法讀取已儲存的程式，仍可建立新程式。",
            "无法读取已保存的程序，仍可建立新程序。",
            "保存済みプログラムを読み込めませんでした。新しいプログラムは作成できます。"));

        // ── 19 PCR plate setup／19.1 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.CustomPcr",
            "Custom PCR Reaction", "Custom PCR 反應", "Custom PCR 反应", "カスタム PCR 反応"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.CustomPcrHint",
            "Clear to skip Custom PCR and tap Next.", "不做 Custom PCR 請取消勾選後按「下一步」。",
            "不做 Custom PCR 请取消勾选后按“下一步”。", "カスタム PCR を行わない場合はチェックを外して「次へ」。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.PositiveControl",
            "Positive Control", "陽性對照", "阳性对照", "陽性コントロール"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.NegativeControl",
            "Negative Control", "陰性對照", "阴性对照", "陰性コントロール"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.Samples",
            "Samples", "樣本", "样本", "サンプル"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.Mastermixes",
            "Mastermixes / Sample", "Mastermix／樣本", "Mastermix／样本", "マスターミックス／サンプル"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.Load",
            "Load", "排列方式", "排列方式", "配置方法"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.AutoFill",
            "Auto Fill", "自動排列", "自动排列", "自動配置"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.ManualLoad",
            "Manual Load", "手動排列", "手动排列", "手動配置"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.Capacity",
            "Wells needed {0} / available {1}", "需要 {0} 孔／可用 {1} 孔", "需要 {0} 孔／可用 {1} 孔", "必要 {0} ウェル／使用可能 {1} ウェル"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.InsufficientTitle",
            "Insufficient well capacity", "孔位不足", "孔位不足", "ウェル数不足"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.InsufficientMessage",
            "This setup needs {0} wells, but only {1} are available after reserving 24 wells for diluent. Reduce the counts and try again.",
            "此設定需要 {0} 孔，扣除 diluent 的 24 孔後只剩 {1} 孔可用，請減少數量後再試。",
            "此设置需要 {0} 孔，扣除 diluent 的 24 孔后只剩 {1} 孔可用，请减少数量后再试。",
            "この設定には {0} ウェルが必要ですが、希釈液用の 24 ウェルを除くと {1} ウェルしかありません。数を減らしてください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.ClearSamplesTitle",
            "Sample count changed", "樣本數已變更", "样本数已变更", "サンプル数の変更"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Pcr.ClearSamplesMessage",
            "{0} samples are already entered, more than the new limit of {1}. Continuing will clear all entered samples.",
            "已登錄 {0} 個樣本，超過新上限 {1} 個。繼續將清除所有已登錄的樣本。",
            "已登录 {0} 个样本，超过新上限 {1} 个。继续将清除所有已登录的样本。",
            "すでに {0} 件のサンプルが登録されており、新しい上限 {1} 件を超えています。続行すると登録済みサンプルがすべて消去されます。"));

        // ── 20 Custom assay assignment／20.1 溶出液不足 ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.Volume",
            "Volume", "體積", "体积", "容量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.NucleicAcidInput",
            "Total Nucleic Acid Input", "核酸總量", "核酸总量", "核酸総量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.PcrSampleVolume",
            "PCR Sample Volume", "PCR 樣本體積", "PCR 样本体积", "PCR サンプル量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.MastermixVolume",
            "Mastermix Volume", "Mastermix 體積", "Mastermix 体积", "Mastermix 量"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.PcrDisabled",
            "Custom PCR not selected in PCR plate setup", "PCR plate setup 未選擇 Custom PCR",
            "PCR plate setup 未选择 Custom PCR", "PCR plate setup で Custom PCR が未選択"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.NotExtractionKit",
            "{0} is not an extraction kit. Please scan an IntelliPrep extraction kit.",
            "{0} 不是萃取套組，請掃描 IntelliPrep 萃取套組。",
            "{0} 不是提取套组，请扫描 IntelliPrep 提取套组。",
            "{0} は抽出キットではありません。IntelliPrep 抽出キットをスキャンしてください。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.VolumeCheck",
            "Elution needed per sample: {0} µL / kit elution: {1} µL",
            "每個樣本需要溶出液 {0} µL／套組溶出體積 {1} µL",
            "每个样本需要洗脱液 {0} µL／套组洗脱体积 {1} µL",
            "サンプルあたりの必要溶出液 {0} µL／キット溶出量 {1} µL"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.VolumeRequired",
            "Elution needed per sample: {0} µL", "每個樣本需要溶出液 {0} µL",
            "每个样本需要洗脱液 {0} µL", "サンプルあたりの必要溶出液 {0} µL"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.InsufficientTitle",
            "Insufficient elution sample volume", "溶出樣本體積不足", "洗脱样本体积不足", "溶出サンプル量が不足しています"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Assay.InsufficientMessage",
            "Each sample needs {0} µL of elution, but the kit elutes only {1} µL. Reduce the quantification volume, NanoDrop, PCR sample volume or mastermix count.",
            "每個樣本需要 {0} µL 溶出液，但套組只溶出 {1} µL。請減少定量體積、NanoDrop、PCR 樣本體積或 Mastermix 數。",
            "每个样本需要 {0} µL 洗脱液，但套组只洗脱 {1} µL。请减少定量体积、NanoDrop、PCR 样本体积或 Mastermix 数。",
            "サンプルあたり {0} µL の溶出液が必要ですが、キットの溶出量は {1} µL です。定量量、NanoDrop、PCR サンプル量または Mastermix 数を減らしてください。"));

        // ── 21 PCR plate setup（Auto-fill） ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.Orientation",
            "Sample Orientation", "樣本排列方向", "样本排列方向", "サンプルの並び方向"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.Vertical",
            "Vertical", "縱向（Vertical）", "纵向（Vertical）", "縦（Vertical）"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.Horizontal",
            "Horizontal", "橫向（Horizontal）", "横向（Horizontal）", "横（Horizontal）"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.Legend",
            "Corresponding Mastermix color", "對應 Mastermix 顏色", "对应 Mastermix 颜色", "対応する Mastermix の色"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.LabelHint",
            "S = Sample, N = Negative control, P = Positive control, D = Diluent",
            "S＝樣本、N＝陰性對照、P＝陽性對照、D＝Diluent",
            "S＝样本、N＝阴性对照、P＝阳性对照、D＝Diluent",
            "S＝サンプル、N＝陰性コントロール、P＝陽性コントロール、D＝Diluent"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.Summary",
            "Sample {0} · NC {1} · PC {2} · Diluent {3} wells",
            "樣本 {0}、NC {1}、PC {2}、Diluent {3} 孔",
            "样本 {0}、NC {1}、PC {2}、Diluent {3} 孔",
            "サンプル {0}・NC {1}・PC {2}・Diluent {3} ウェル"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.NoCustomPcr",
            "Custom PCR is not selected in PCR plate setup, so no plate layout is needed. Tap Confirm to continue.",
            "PCR plate setup 未選擇 Custom PCR，不需排列 PCR 盤，請按「確認」繼續。",
            "PCR plate setup 未选择 Custom PCR，不需排列 PCR 板，请按“确认”继续。",
            "PCR plate setup で Custom PCR が未選択のため、プレート配置は不要です。「確認」で続行します。"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Layout.ManualPending",
            "Manual Load (screens 23/24) is not available yet. The auto-fill layout is shown for now.",
            "手動排列（畫面 23／24）尚未提供，暫以自動排列顯示。",
            "手动排列（画面 23／24）尚未提供，暂以自动排列显示。",
            "手動配置（画面 23／24）はまだ使用できません。暫定で自動配置を表示しています。"));

        // ── 22 緩衝液用量提醒（Custom） ──
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.NanoDrop",
            "NanoDrop", "NanoDrop", "NanoDrop", "NanoDrop"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.NanoDropBlank",
            "Blank", "Blank", "Blank", "ブランク"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.NotUsed",
            "Not used", "未使用", "未使用", "使用しない"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.PcrSetup",
            "Custom PCR setup", "Custom PCR 試劑", "Custom PCR 试剂", "Custom PCR 試薬"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.Container",
            "Container", "容器", "容器", "容器"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.EluteSample",
            "Each elute sample", "每個溶出樣本", "每个洗脱样本", "溶出サンプルごと"));
        seeds.AddRange(CreateGroup(ref id, "Run", "Buffer.NoCustomPcr",
            "Custom PCR is not selected, so no PCR reagents are needed.",
            "未選擇 Custom PCR，不需準備 PCR 試劑。",
            "未选择 Custom PCR，不需准备 PCR 试剂。",
            "Custom PCR が未選択のため、PCR 試薬は不要です。"));

        // ── SRS 帳號分級：密碼政策與鎖定畫面強制登出 ──
        seeds.AddRange(CreateGroup(ref id, "PasswordUI", "RuleRequireLetter",
            "Contains a letter", "包含英文字母", "包含英文字母", "英字を含む"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "ForceLogout",
            "Force Logout", "強制登出", "强制登出", "強制ログアウト"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "VerifyUsernamePrompt",
            "Enter your username to verify", "請輸入您的帳號以確認身份", "请输入您的账号以确认身份", "本人確認のためアカウントを入力"));
        seeds.AddRange(CreateGroup(ref id, "Lock", "VerifyPasswordPrompt",
            "Enter your password", "請輸入您的密碼", "请输入您的密码", "パスワードを入力"));

        // ── SRS 服務層權限檢查 ──
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorPermission",
            "You do not have permission to perform this action.", "您沒有執行此操作的權限。",
            "您没有执行此操作的权限。", "この操作を行う権限がありません。"));
        seeds.AddRange(CreateGroup(ref id, "Data", "ErrorPermission",
            "You do not have permission to access this data.", "您沒有存取此資料的權限。",
            "您没有访问此数据的权限。", "このデータにアクセスする権限がありません。"));

        // ── SRS FR-PWD-003：暫時密碼有效期限 ──
        seeds.AddRange(CreateGroup(ref id, "Login", "TempPasswordExpired",
            "Your temporary password has expired. Please ask the administrator to reset it.",
            "暫時密碼已過期，請聯絡管理員重新設定。",
            "临时密码已过期，请联系管理员重新设置。",
            "一時パスワードの有効期限が切れました。管理者に再設定を依頼してください。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TempPasswordValidity",
            "This password is valid for {0} minutes.",
            "此密碼 {0} 分鐘內有效。",
            "此密码 {0} 分钟内有效。",
            "このパスワードの有効期限は {0} 分です。"));

        // ── SRS FR-USR-001／FR-ADM-001：帳號數量上限 ──
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorMaxUsers",
            "The user account limit ({0}) has been reached. Delete unused accounts first.",
            "使用者帳號已達上限（{0} 組），請先刪除不使用的帳號。",
            "用户账号已达上限（{0} 个），请先删除不使用的账号。",
            "ユーザーアカウントが上限（{0} 件）に達しました。不要なアカウントを削除してください。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorMaxAdmins",
            "Only one active administrator is allowed.",
            "系統只能有一組啟用中的管理員帳號。",
            "系统只能有一个启用中的管理员账号。",
            "有効な管理者アカウントは 1 つのみです。"));

        // ── SRS FR-ADM：Admin 轉移（正常登出後執行）與開機無 Admin 提醒 ──
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferAdmin",
            "Assign as Next Admin", "指定接任 Admin", "指定接任 Admin", "次の管理者に指定"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "CancelTransfer",
            "Cancel Admin Transfer", "取消 Admin 轉移", "取消 Admin 转移", "管理者移行を取り消す"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferConfirmTitle",
            "Admin Transfer", "Admin 轉移", "Admin 转移", "管理者の移行"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferConfirmMessage",
            "{0} will become the Admin after you log out. Your account will become a User at the same time. You can cancel this any time before logging out.",
            "您正常登出後，{0} 將成為 Admin，您的帳號同時改為 User。登出前可隨時取消。",
            "您正常登出后，{0} 将成为 Admin，您的账号同时改为 User。登出前可随时取消。",
            "ログアウト後、{0} が管理者になり、あなたのアカウントはユーザーに変更されます。ログアウト前ならいつでも取り消せます。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferReplaceNote",
            "This replaces the previous assignment ({0}).",
            "原本指定的 {0} 將被取代。",
            "原本指定的 {0} 将被取代。",
            "以前の指定（{0}）は置き換えられます。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferRequested",
            "{0} will become the Admin after you log out.",
            "已指定 {0}，將於您登出後成為 Admin。",
            "已指定 {0}，将于您登出后成为 Admin。",
            "{0} はログアウト後に管理者になります。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferCancelled",
            "The Admin transfer has been cancelled.", "已取消 Admin 轉移。", "已取消 Admin 转移。", "管理者の移行を取り消しました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferPendingTag",
            "Next Admin (after logout)", "待接任 Admin", "待接任 Admin", "次の管理者（ログアウト後）"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorTransferTarget",
            "Only an active, unlocked User account can be assigned as the next Admin.",
            "只能指定啟用中且未鎖定的一般使用者帳號接任 Admin。",
            "只能指定启用中且未锁定的一般用户账号接任 Admin。",
            "次の管理者に指定できるのは、有効でロックされていないユーザーアカウントのみです。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferCompleted",
            "The Admin role has been transferred to {0}. {1} is now a User.",
            "Admin 已轉移給 {0}，{1} 已改為 User。",
            "Admin 已转移给 {0}，{1} 已改为 User。",
            "管理者を {0} に移行しました。{1} はユーザーになりました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "TransferAborted",
            "The Admin transfer was not performed because {0} is no longer eligible. The Admin is unchanged.",
            "Admin 轉移未執行：{0} 已不符接任資格，Admin 維持不變。",
            "Admin 转移未执行：{0} 已不符接任资格，Admin 维持不变。",
            "{0} が条件を満たさなくなったため、管理者の移行は行われませんでした。管理者は変更されていません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "NoAdminTitle",
            "No Admin Account", "沒有 Admin 帳號", "没有 Admin 账号", "管理者アカウントがありません"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "NoAdminMessage",
            "There is no active Admin account. Account management is unavailable. Please contact service personnel to set up an Admin account.",
            "系統目前沒有啟用中的 Admin 帳號，無法進行帳號管理。請聯絡服務人員設定 Admin 帳號。",
            "系统目前没有启用中的 Admin 账号，无法进行账号管理。请联系服务人员设置 Admin 账号。",
            "有効な管理者アカウントがないため、アカウント管理を利用できません。サービス担当者に管理者アカウントの設定を依頼してください。"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "LogoutAdminTransferNote",
            "After you log out, {0} will become the Admin and your account will become a User.",
            "登出後 {0} 將接任 Admin，您的帳號將改為 User。",
            "登出后 {0} 将接任 Admin，您的账号将改为 User。",
            "ログアウト後、{0} が管理者になり、あなたのアカウントはユーザーになります。"));

        // ── 使用者 2026-12-28 定案：Service 立即指定 Admin（確認後生效） ──
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "AssignAdmin",
            "Set as Admin", "設為 Admin", "设为 Admin", "管理者に設定"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "AssignAdminConfirm",
            "{0} will become the Admin immediately after you confirm.",
            "確認後 {0} 將立即成為 Admin。",
            "确认后 {0} 将立即成为 Admin。",
            "確認すると、{0} はすぐに管理者になります。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "AssignAdminReplaceNote",
            "The current Admin ({0}) will become a User at the same time.",
            "目前的 Admin（{0}）將同時改為 User。",
            "目前的 Admin（{0}）将同时改为 User。",
            "現在の管理者（{0}）は同時にユーザーに変更されます。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "AssignAdminDone",
            "{0} is now the Admin.", "{0} 已成為 Admin。", "{0} 已成为 Admin。", "{0} が管理者になりました。"));
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "LogoutNoAdminWarning",
            "There is currently no active Admin account. Before logging out, consider assigning an Admin in Account Management.",
            "系統目前沒有啟用中的 Admin 帳號。登出前建議先到帳號管理指定 Admin。",
            "系统目前没有启用中的 Admin 账号。登出前建议先到账号管理指定 Admin。",
            "現在、有効な管理者アカウントがありません。ログアウト前にアカウント管理で管理者を指定することをお勧めします。"));

        // 產品名稱改為 TRIO V2：既有 DB 的 Error.Title 不會被種子更新，改用新 key
        seeds.AddRange(CreateGroup(ref id, "Error", "AppTitle",
            "TRIO V2 Error", "TRIO V2 錯誤", "TRIO V2 错误", "TRIO V2 エラー"));

        // Root 變更帳號名稱（使用者 2026-12-28 定案）
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsername",
            "Change Username", "變更帳號名稱", "变更账号名称", "ユーザー名の変更"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameCurrent",
            "Current username", "目前帳號名稱", "目前账号名称", "現在のユーザー名"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameNew",
            "New username", "新帳號名稱", "新账号名称", "新しいユーザー名"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameRepeat",
            "Re-enter new username", "再次輸入新帳號名稱", "再次输入新账号名称", "新しいユーザー名（再入力）"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameNext",
            "Next", "下一步", "下一步", "次へ"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameNotice",
            "After the change, this account must sign in with the new username. Data, records and permissions are not affected.",
            "變更後此帳號必須以新帳號名稱登入。資料、紀錄與權限不受影響。",
            "变更后此账号必须以新账号名称登录。数据、记录与权限不受影响。",
            "変更後、このアカウントは新しいユーザー名でログインする必要があります。データ、記録、権限には影響しません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameServiceNote",
            "This is the Service account. Make sure service personnel are informed of the new sign-in name.",
            "這是 Service 帳號，請確認已通知服務人員新的登入名稱。",
            "这是 Service 账号，请确认已通知服务人员新的登录名称。",
            "これは Service アカウントです。サービス担当者に新しいログイン名を必ず伝えてください。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameMismatch",
            "The two new usernames do not match.",
            "兩次輸入的新帳號名稱不一致。",
            "两次输入的新账号名称不一致。",
            "入力した新しいユーザー名が一致しません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameSame",
            "The new username is the same as the current one.",
            "新帳號名稱與目前相同。",
            "新账号名称与目前相同。",
            "新しいユーザー名が現在と同じです。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameConfirm",
            "Change username \"{0}\" to \"{1}\"?\n\nThe change takes effect immediately.",
            "確定將帳號「{0}」變更為「{1}」？\n\n確認後立即生效。",
            "确定将账号「{0}」变更为「{1}」？\n\n确认后立即生效。",
            "ユーザー名「{0}」を「{1}」に変更しますか？\n\n確認後すぐに反映されます。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ChangeUsernameDone",
            "The username has been changed to \"{0}\".",
            "帳號名稱已變更為「{0}」。",
            "账号名称已变更为「{0}」。",
            "ユーザー名を「{0}」に変更しました。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorRenameTarget",
            "The username of this account cannot be changed.",
            "此帳號不可變更帳號名稱。",
            "此账号不可变更账号名称。",
            "このアカウントのユーザー名は変更できません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorTargetChanged",
            "This account was changed in the meantime. Please reload the list and try again.",
            "此帳號已被變更，請重新整理清單後再試。",
            "此账号已被变更，请重新整理清单后再试。",
            "このアカウントは変更されています。一覧を更新してから再度お試しください。"));

        // Root 登入後主畫面標題（沿用 Service Mode 頁面，避免誤認為 Service）
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "RootTitle",
            "Root Maintenance Mode", "Root 維護模式", "Root 维护模式", "Root メンテナンスモード"));

        // 帳號刪除與 Admin 指定規則（使用者 2026-12-29 定案）
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "ErrorNeverLoggedIn",
            "This account has never signed in. It must sign in once and change its password before it can be made Admin.",
            "此帳號尚未登入過，需先登入一次並完成變更密碼，才能設為 Admin。",
            "此账号尚未登录过，需先登录一次并完成变更密码，才能设为 Admin。",
            "このアカウントはまだサインインしていません。一度サインインしてパスワードを変更してから管理者に設定してください。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DeletePendingAdminNote",
            "This account is set to become Admin when the current Admin signs out. Deleting it cancels the Admin transfer; no transfer will happen at sign-out.",
            "此帳號已被指定為登出後接任的 Admin。刪除後將取消 Admin 轉移，目前的 Admin 登出時不會轉移。",
            "此账号已被指定为登出后接任的 Admin。删除后将取消 Admin 转移，目前的 Admin 登出时不会转移。",
            "このアカウントは現在の管理者のサインアウト後に管理者になる予定です。削除すると管理者の引き継ぎは取り消され、サインアウト時に引き継がれません。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DeleteAdminNote",
            "This account is the current Admin. After deletion the system will have no Admin until you assign one from the account list (the account must have signed in at least once).",
            "此帳號是目前的 Admin。刪除後系統將暫時沒有 Admin，可再從帳號列表指定新的 Admin（須為登入過的帳號）。",
            "此账号是目前的 Admin。删除后系统将暂时没有 Admin，可再从账号列表指定新的 Admin（须为登录过的账号）。",
            "このアカウントは現在の管理者です。削除後は管理者が不在になります。アカウント一覧から新しい管理者を指定してください（サインイン済みのアカウントに限ります）。"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "InstallationAdminTag",
            "Installation Admin", "安裝初始 Admin", "安装初始 Admin", "初期設定の管理者"));

        // Root 維護功能（第二階段 2A，使用者 2026-12-29 定案）
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "GenerateServicePassword",
            "Generate Service Password",
            "產生 Service 初始密碼",
            "生成 Service 初始密码",
            "Service 初期パスワード生成"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "GenerateServicePasswordSub",
            "Shown only once",
            "密碼只顯示一次",
            "密码只显示一次",
            "パスワードは一度だけ表示されます"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "FactorySelfCheck",
            "Factory Self-Check",
            "出廠自檢",
            "出厂自检",
            "出荷前セルフチェック"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "FactorySelfCheckSub",
            "Check, then complete factory setup",
            "檢查通過後完成出廠",
            "检查通过后完成出厂",
            "チェック後に出荷を完了"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "MachineUuid",
            "Machine UUID: {0}",
            "機台 UUID：{0}",
            "机台 UUID：{0}",
            "装置 UUID：{0}"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "FactoryCompletedAt",
            "Last factory completion: {0}",
            "上次完成出廠：{0}",
            "上次完成出厂：{0}",
            "前回の出荷完了：{0}"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "FactoryNever",
            "Factory setup not completed yet",
            "尚未完成出廠",
            "尚未完成出厂",
            "出荷はまだ完了していません"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "GenerateConfirm",
            "A new initial password will be generated for the Service account and the current password will stop working immediately. The password is shown only once, so be ready to record it. Generate now?",
            "將為 Service 帳號產生新的初始密碼，目前的密碼立即失效。密碼只會顯示一次，請先準備好記錄。確定要產生嗎？",
            "将为 Service 账号生成新的初始密码，目前的密码立即失效。密码只会显示一次，请先准备好记录。确定要生成吗？",
            "Service アカウントの新しい初期パスワードを生成します。現在のパスワードはすぐに無効になります。パスワードは一度だけ表示されるため、記録の準備をしてください。生成しますか？"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "GeneratedTitle",
            "Service Initial Password",
            "Service 初始密碼",
            "Service 初始密码",
            "Service 初期パスワード"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "GeneratedMessage",
            "Account: {0}\nMachine UUID: {1}\n\n🔐  {2}\n\nThis password is shown only this once and cannot be viewed again after closing. Service must change it at first sign-in.",
            "帳號：{0}\n機台 UUID：{1}\n\n🔐  {2}\n\n此密碼只顯示這一次，關閉後無法再查看。Service 首次登入時須變更密碼。",
            "账号：{0}\n机台 UUID：{1}\n\n🔐  {2}\n\n此密码只显示这一次，关闭后无法再查看。Service 首次登录时须变更密码。",
            "アカウント：{0}\n装置 UUID：{1}\n\n🔐  {2}\n\nこのパスワードは今回だけ表示され、閉じると再表示できません。Service は初回サインイン時に変更する必要があります。"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "GeneratedClose",
            "I have recorded it",
            "我已記錄",
            "我已记录",
            "記録しました"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "ErrorNoService",
            "There is not exactly one Service account, so the initial password cannot be generated.",
            "找不到唯一的 Service 帳號，無法產生初始密碼。",
            "找不到唯一的 Service 账号，无法生成初始密码。",
            "Service アカウントが一つに特定できないため、初期パスワードを生成できません。"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "SelfCheckTitle",
            "Factory Self-Check",
            "出廠前系統自檢",
            "出厂前系统自检",
            "出荷前システムセルフチェック"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "Recheck",
            "Check Again",
            "重新檢查",
            "重新检查",
            "再チェック"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CompleteFactory",
            "Complete Factory Setup",
            "完成出廠",
            "完成出厂",
            "出荷完了"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "AllPassed",
            "All checks passed. You can complete factory setup.",
            "全部通過，可以完成出廠。",
            "全部通过，可以完成出厂。",
            "すべて合格しました。出荷を完了できます。"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "SomeFailed",
            "{0} check(s) failed. Fix them and check again.",
            "有 {0} 項未通過，修正後請重新檢查。",
            "有 {0} 项未通过，修正后请重新检查。",
            "{0} 件が不合格です。修正してから再チェックしてください。"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CheckSingleService",
            "Exactly one Service account, enabled",
            "Service 帳號只有一組且已啟用",
            "Service 账号只有一组且已启用",
            "Service アカウントが一つだけで有効"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CheckServiceInitialPassword",
            "Service initial password generated and not yet changed",
            "已產生 Service 初始密碼，且尚未被變更",
            "已生成 Service 初始密码，且尚未被变更",
            "Service 初期パスワードが生成済みで未変更"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CheckRootAccount",
            "Root account exists and is enabled",
            "Root 帳號存在且已啟用",
            "Root 账号存在且已启用",
            "Root アカウントが存在し有効"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CheckActiveAdmin",
            "Exactly one enabled Admin",
            "有一組啟用中的 Admin",
            "有一组启用中的 Admin",
            "有効な管理者が一つ"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CheckInstallationUuid",
            "Machine UUID generated",
            "已產生機台 UUID",
            "已生成机台 UUID",
            "装置 UUID が生成済み"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CheckSeedCredentialsRemoved",
            "Seed password file (seed_credentials.json) removed",
            "種子密碼檔（seed_credentials.json）已移除",
            "种子密码文件（seed_credentials.json）已移除",
            "シードパスワードファイル（seed_credentials.json）が削除済み"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CheckDatabaseIntegrity",
            "Database integrity check passed",
            "資料庫完整性檢查通過",
            "数据库完整性检查通过",
            "データベース整合性チェックに合格"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CompleteConfirm",
            "After completion, {0} User account(s) will be deleted (records are kept in the database; Admin, Service and Root are not affected), and the completion time and machine UUID will be recorded.\n\nComplete factory setup now?",
            "完成出廠後，將刪除 {0} 個一般 User 帳號（帳號資料保留在資料庫；Admin、Service、Root 不受影響），並記錄出廠時間與機台 UUID。\n\n確定要完成出廠嗎？",
            "完成出厂后，将删除 {0} 个一般 User 账号（账号数据保留在数据库；Admin、Service、Root 不受影响），并记录出厂时间与机台 UUID。\n\n确定要完成出厂吗？",
            "完了すると、一般ユーザー {0} 件が削除され（データはデータベースに保持。管理者、Service、Root は影響なし）、出荷時刻と装置 UUID が記録されます。\n\n出荷を完了しますか？"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CompleteDone",
            "Factory setup completed. {0} User account(s) were deleted.",
            "已完成出廠，已刪除 {0} 個一般 User 帳號。",
            "已完成出厂，已删除 {0} 个一般 User 账号。",
            "出荷を完了しました。一般ユーザー {0} 件を削除しました。"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "ErrorSelfCheckFailed",
            "Some checks failed, so factory setup cannot be completed.",
            "自檢有項目未通過，無法完成出廠。",
            "自检有项目未通过，无法完成出厂。",
            "不合格の項目があるため、出荷を完了できません。"));

        // ServiceMode：帳號管理卡片（Service／Root 的入口由右上角選單移到主畫面卡片）
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "CardAccountMgmt",
            "Account Management",
            "帳號管理",
            "账号管理",
            "アカウント管理"));
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "CardAccountMgmtSub",
            "Create and delete accounts, reset passwords, assign Admin",
            "建立／刪除帳號、重設密碼、指定 Admin",
            "创建／删除账号、重设密码、指定 Admin",
            "アカウントの作成・削除、パスワード再設定、Admin 指定"));

        // ServiceMode：UV 消毒卡片（僅 Service；使用者 2026-12-31 定案）
        seeds.AddRange(CreateGroup(ref id, "ServiceMode", "CardUvSub",
            "Run UV decontamination of the chamber",
            "執行艙內 UV 除污",
            "执行舱内 UV 除污",
            "チャンバー内の UV 除染を実行"));

        // AccountMgmt：已刪除帳號（僅 Service／Root 可見，唯讀；使用者 2026-12-31 定案）
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DeletedSection",
            "Deleted accounts", "已刪除帳號", "已删除账号", "削除済みアカウント"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DeletedAtShort",
            "Deleted {0}", "刪除於 {0}", "删除于 {0}", "{0} に削除"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailAccountUid",
            "Account unique ID", "帳號唯一識別碼", "账号唯一识别码", "アカウント固有 ID"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailDeletedAt",
            "Deleted at", "刪除時間", "删除时间", "削除日時"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailDeletedBy",
            "Deleted by", "刪除者", "删除者", "削除者"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DetailDataRecords",
            "Experiment records still retained", "保存中的實驗紀錄", "保存中的实验记录", "保存中の実験記録"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DataRecordsValue",
            "{0} record(s), latest {1}", "{0} 筆，最近一筆 {1}", "{0} 笔，最近一笔 {1}", "{0} 件、最新 {1}"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DataRecordsNone",
            "None", "無", "无", "なし"));
        seeds.AddRange(CreateGroup(ref id, "AccountMgmt", "DataPermanentNote",
            "Installation Admin: records are kept permanently",
            "安裝初始 Admin：資料永久保存",
            "安装初始 Admin：数据永久保存",
            "初期インストール Admin：データは永久保存"));

        // 變更顯示名稱（右上角選單；User、Admin、Service，Root 不提供。使用者 2026-12-31 定案）
        seeds.AddRange(CreateGroup(ref id, "UserMenu", "ChangeDisplayName",
            "Change Display Name", "變更顯示名稱", "变更显示名称", "表示名の変更"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "Current",
            "Current display name", "目前的顯示名稱", "目前的显示名称", "現在の表示名"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "New",
            "New display name", "新的顯示名稱", "新的显示名称", "新しい表示名"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "Notice",
            "The display name is only shown on screen. You still sign in with your username.",
            "顯示名稱只用於畫面顯示，登入仍使用帳號名稱。",
            "显示名称只用于画面显示，登录仍使用账号名称。",
            "表示名は画面表示のみに使われます。サインインには引き続きユーザー名を使用します。"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "Save",
            "Save", "儲存", "保存", "保存"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "ErrorEmpty",
            "Enter a display name.", "請輸入顯示名稱。", "请输入显示名称。", "表示名を入力してください。"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "ErrorInvalid",
            "The display name can be at most {0} characters and cannot contain control characters.",
            "顯示名稱最多 {0} 個字，且不可包含控制字元。",
            "显示名称最多 {0} 个字，且不可包含控制字符。",
            "表示名は {0} 文字以内で、制御文字は使用できません。"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "ErrorSame",
            "This is already your display name.", "與目前的顯示名稱相同。", "与目前的显示名称相同。", "現在の表示名と同じです。"));
        seeds.AddRange(CreateGroup(ref id, "DisplayName", "Success",
            "Your display name is now \"{0}\".", "顯示名稱已變更為「{0}」。", "显示名称已变更为“{0}”。", "表示名を「{0}」に変更しました。"));

        // RootMaint：完成出廠改為永久刪除（使用者 2026-12-31 定案；舊的 CompleteConfirm／CompleteDone 不再使用）
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CompleteConfirmPurge",
            "After completion, {0} active User account(s) and {1} deleted account(s) will be permanently removed, together with their {2} experiment record(s). This cannot be undone. The installation Admin, Admin, Service and Root are not affected. The completion time and machine UUID will be recorded.\n\nComplete factory setup now?",
            "完成出廠後，將永久刪除 {0} 個使用中的一般 User 帳號、{1} 個已刪除帳號，以及這些帳號的 {2} 筆實驗資料，無法復原（安裝初始 Admin、Admin、Service、Root 不受影響），並記錄出廠時間與機台 UUID。\n\n確定要完成出廠嗎？",
            "完成出厂后，将永久删除 {0} 个使用中的一般 User 账号、{1} 个已删除账号，以及这些账号的 {2} 笔实验数据，无法恢复（安装初始 Admin、Admin、Service、Root 不受影响），并记录出厂时间与机台 UUID。\n\n确定要完成出厂吗？",
            "完了すると、使用中の一般ユーザー {0} 件と削除済みアカウント {1} 件、およびその実験データ {2} 件が完全に削除されます（元に戻せません。初期インストール Admin、管理者、Service、Root は影響なし）。出荷時刻と装置 UUID が記録されます。\n\n出荷を完了しますか？"));
        seeds.AddRange(CreateGroup(ref id, "RootMaint", "CompleteDonePurge",
            "Factory setup completed. {0} account(s) and {1} experiment record(s) were permanently removed.",
            "已完成出廠，已永久刪除 {0} 個帳號、{1} 筆實驗資料。",
            "已完成出厂，已永久删除 {0} 个账号、{1} 笔实验数据。",
            "出荷を完了しました。アカウント {0} 件と実験データ {1} 件を完全に削除しました。"));

        // ══════════════════════════════════════════
        // MaintLog 模組 — 系統事件紀錄／Root 歷程／系統設定（Root 第二階段 2B）
        // ══════════════════════════════════════════
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "CardEventLog",
            "System Event Log",
            "系統事件紀錄",
            "系统事件记录",
            "システムイベントログ"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "CardEventLogSub",
            "Search system logs by period and account (including archives)",
            "依期間、帳號查詢系統 Log（含封存）",
            "依期间、账号查询系统 Log（含封存）",
            "期間・アカウントでシステムログを検索（アーカイブ含む）"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "CardRootHistory",
            "Root History",
            "Root 歷程",
            "Root 历程",
            "Root 履歴"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "CardRootHistorySub",
            "Root sign-ins, sign-outs and maintenance operations",
            "Root 帳號的登入、登出與維護操作",
            "Root 账号的登录、登出与维护操作",
            "Root のログイン・ログアウト・保守操作"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "CardSettings",
            "System Settings",
            "系統設定",
            "系统设置",
            "システム設定"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "CardSettingsSub",
            "View system settings (read-only)",
            "檢視系統設定值（唯讀）",
            "查看系统设置值（只读）",
            "システム設定値を表示（読み取り専用）"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Today",
            "Today",
            "今天",
            "今天",
            "今日"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Last7Days",
            "Last 7 days",
            "最近 7 天",
            "最近 7 天",
            "過去 7 日"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Last30Days",
            "Last 30 days",
            "最近 30 天",
            "最近 30 天",
            "過去 30 日"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "AllTime",
            "All",
            "全部",
            "全部",
            "すべて"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "From",
            "From",
            "起",
            "起",
            "開始"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "To",
            "To",
            "迄",
            "止",
            "終了"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Account",
            "Account",
            "帳號",
            "账号",
            "アカウント"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "AllAccounts",
            "All accounts",
            "全部帳號",
            "全部账号",
            "すべてのアカウント"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Level",
            "Level",
            "等級",
            "等级",
            "レベル"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "AllLevels",
            "All levels",
            "全部等級",
            "全部等级",
            "すべてのレベル"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Category",
            "Category",
            "分類",
            "分类",
            "分類"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "AllCategories",
            "All categories",
            "全部分類",
            "全部分类",
            "すべての分類"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Keyword",
            "Keyword",
            "關鍵字",
            "关键字",
            "キーワード"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Search",
            "Search",
            "查詢",
            "查询",
            "検索"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Searching",
            "Searching...",
            "查詢中…",
            "查询中…",
            "検索中…"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ColTime",
            "Time",
            "時間",
            "时间",
            "日時"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ColCode",
            "Code",
            "代碼",
            "代码",
            "コード"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ColMessage",
            "Message",
            "訊息",
            "信息",
            "メッセージ"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ResultSummary",
            "{0} record(s) found (searched the active log and {1} archive file(s)). Tap a record to see details.",
            "共 {0} 筆（已搜尋目前的 Log 與 {1} 個封存檔）。點選一筆可查看詳細內容。",
            "共 {0} 笔（已搜索目前的 Log 与 {1} 个封存文件）。点选一笔可查看详细内容。",
            "{0} 件（現在のログと {1} 件のアーカイブを検索）。行をタップすると詳細を表示します。"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ResultTruncated",
            "More than {0} records match. Only the newest {0} are shown; narrow the period or add filters.",
            "符合的紀錄超過 {0} 筆，只顯示最新的 {0} 筆，請縮小期間或增加篩選條件。",
            "符合的记录超过 {0} 笔，只显示最新的 {0} 笔，请缩小期间或增加筛选条件。",
            "該当するログが {0} 件を超えています。最新の {0} 件のみ表示します。期間を絞るか条件を追加してください。"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "Unreadable",
            "Could not read: {0}",
            "無法讀取：{0}",
            "无法读取：{0}",
            "読み取れませんでした：{0}"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "NoResult",
            "No records match the filters.",
            "沒有符合條件的紀錄。",
            "没有符合条件的记录。",
            "条件に一致するログはありません。"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "DeletedTag",
            " (deleted)",
            "（已刪除）",
            "（已删除）",
            "（削除済み）"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ColKey",
            "Key",
            "設定鍵",
            "设置键",
            "キー"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ColValue",
            "Value",
            "設定值",
            "设置值",
            "値"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "ColDescription",
            "Description",
            "說明",
            "说明",
            "説明"));
        seeds.AddRange(CreateGroup(ref id, "MaintLog", "SettingsNote",
            "{0} setting(s). This screen is read-only; settings cannot be changed here. 🔒 marks values written automatically by the system.",
            "共 {0} 項設定。此畫面僅供檢視，無法修改設定；🔒 表示由系統自動寫入的值。",
            "共 {0} 项设置。此画面仅供查看，无法修改设置；🔒 表示由系统自动写入的值。",
            "設定 {0} 件。この画面は表示専用で、設定は変更できません。🔒 はシステムが自動で書き込む値です。"));

        return seeds;
    }

    /// <summary>
    /// 建立同一 ResourceKey 的四語系資料群組
    /// </summary>
    /// <param name="id">自動遞增 ID 計數器</param>
    /// <param name="module">功能模組</param>
    /// <param name="key">資源鍵值</param>
    /// <param name="en">英文</param>
    /// <param name="zhTw">繁體中文</param>
    /// <param name="zhCn">簡體中文</param>
    /// <param name="ja">日語</param>
    private static List<LocalizedString> CreateGroup(
        ref int id, string module, string key,
        string en, string zhTw, string zhCn, string ja)
    {
        var values = new[] { en, zhTw, zhCn, ja };
        var result = new List<LocalizedString>();

        for (int i = 0; i < Languages.Length; i++)
        {
            result.Add(new LocalizedString
            {
                Id = id++,
                Module = module,
                ResourceKey = key,
                LanguageCode = Languages[i],
                Value = values[i],
                Description = $"{module}.{key}"
            });
        }

        return result;
    }
}
