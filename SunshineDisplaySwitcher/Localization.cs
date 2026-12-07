using System;
using System.Collections.Generic;

namespace SunshineDisplaySwitcher
{
    public enum AppLanguage
    {
        English = 0,
        Cantonese = 1,
        TraditionalChinese = 2
    }

    public static class Localization
    {
        public static AppLanguage ParseLanguage(string code)
        {
            if (string.Equals(code, "yue", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(code, "zh-HK", StringComparison.OrdinalIgnoreCase))
            {
                return AppLanguage.Cantonese;
            }
            if (string.Equals(code, "zh-TW", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(code, "zh-Hant", StringComparison.OrdinalIgnoreCase))
            {
                return AppLanguage.TraditionalChinese;
            }
            return AppLanguage.English;
        }

        public static string ToCode(AppLanguage lang)
        {
            switch (lang)
            {
                case AppLanguage.Cantonese: return "yue";
                case AppLanguage.TraditionalChinese: return "zh-TW";
                default: return "en";
            }
        }

        public static string GetFontFamily(AppLanguage lang)
        {
            return lang == AppLanguage.English ? "Segoe UI" : "Microsoft JhengHei UI";
        }

        public static string FormatTopology(AppLanguage lang, DisplayTopology topology)
        {
            switch (topology)
            {
                case DisplayTopology.Internal:
                    return Get(lang, "TopoInternal");
                case DisplayTopology.Clone:
                    return Get(lang, "TopoClone");
                case DisplayTopology.Extend:
                    return Get(lang, "TopoExtend");
                case DisplayTopology.External:
                    return Get(lang, "TopoExternal");
                default:
                    return Get(lang, "TopoUnknown");
            }
        }

        public static string Get(AppLanguage lang, string key)
        {
            Dictionary<string, string> dict;
            if (lang == AppLanguage.Cantonese) dict = CantoneseStrings;
            else if (lang == AppLanguage.TraditionalChinese) dict = TraditionalChineseStrings;
            else dict = EnglishStrings;

            string val;
            if (dict.TryGetValue(key, out val)) return val;
            if (EnglishStrings.TryGetValue(key, out val)) return val;
            return key;
        }

        private static readonly Dictionary<string, string> EnglishStrings = new Dictionary<string, string>
        {
            { "AppTitle", "Sunshine Display Switcher" },
            { "AppSubtitle", "Auto-switches to your second screen when Sunshine connects, and restores on disconnect" },
            { "LanguageLabel", "Language:" },
            { "BadgeIdle", "MONITORING" },
            { "BadgeStreaming", "STREAMING" },
            { "BadgePaused", "PAUSED" },

            { "GroupStatus", "Live Status" },
            { "EnableAutoSwitch", "Enable Auto-Switch when Sunshine remote connects" },
            { "LabelSunshine", "Sunshine:" },
            { "LabelDisplay", "Current Display:" },
            { "LabelAudio", "Current Audio:" },
            { "LabelSnapshot", "Saved Snapshot:" },
            { "Checking", "Checking..." },
            { "LogOk", "Log OK" },
            { "LogMissing", "Log not found" },
            { "NoPlayback", "No active playback device" },
            { "SnapshotNone", "None (captures automatically before switching)" },
            { "DetectedCount", "{0} detected" },

            { "GroupRules", "Switching Rules & Preferences" },
            { "LabelOnConnect", "On Connect:" },
            { "ConnectSecondOnly", "Second screen only (Win+P -> External)" },
            { "ConnectExtend", "Extend displays" },
            { "ConnectSpecific", "Specific display only" },
            { "LabelTargetDisplay", "Target Display:" },
            { "LabelOnDisconnect", "On Disconnect:" },
            { "DisconnectRestore", "Restore previous display setup" },
            { "DisconnectPcOnly", "PC screen only (Win+P -> Internal)" },
            { "DisconnectExtend", "Extend displays" },
            { "LabelDelay", "Switch Delay (ms):" },
            { "LabelLogPath", "Sunshine Log:" },
            { "Browse", "Browse..." },
            { "RestoreOnlyIfSwitched", "Only restore on disconnect if auto-switch ran" },
            { "ShowNotifications", "Show tray notifications" },
            { "StartMinimized", "Start minimized to system tray" },
            { "StartWithWindows", "Start automatically with Windows" },
            { "TrayTip", "Tip: Closing this window minimizes it to the tray. Use 'Exit App' to stop monitoring." },

            { "GroupAudio", "Main Screen Audio Output" },
            { "LabelMainAudio", "Main Audio Device:" },
            { "SwitchAudioNow", "Switch Audio Now" },
            { "SwitchAudioStartup", "Switch audio on computer/app startup" },
            { "SwitchAudioMainScreen", "Switch audio when returning to main screen" },
            { "SwitchAudioWake", "Switch audio when waking from sleep / hibernate" },
            { "SetVolume", "Also set volume (%) when switching:" },

            { "BtnTestSwitch", "Test: Switch to 2nd Screen" },
            { "BtnTestRestore", "Test: Restore Previous" },
            { "BtnRefresh", "Refresh Displays" },
            { "BtnHideTray", "Hide to Tray" },
            { "BtnExit", "Exit App" },

            { "GroupLog", "Activity Log" },
            { "BtnClearLog", "Clear Log" },

            { "TrayStatusPrefix", "Status: " },
            { "TraySecondScreenActive", " (2nd Screen Active)" },
            { "TrayAutoSwitchEnabled", "Auto-Switch Enabled" },
            { "TraySwitchNow", "Switch to Second Screen Now" },
            { "TrayRestoreNow", "Restore Previous Display" },
            { "TrayAudioNow", "Switch Audio to Main Device" },
            { "TrayOpen", "Open Window" },
            { "TrayExit", "Exit" },
            { "TrayStillRunning", "Still running in the system tray and monitoring Sunshine." },

            { "TopoInternal", "PC screen only (Internal)" },
            { "TopoClone", "Duplicate (Clone)" },
            { "TopoExtend", "Extend" },
            { "TopoExternal", "Second screen only (External)" },
            { "TopoUnknown", "Custom / Unknown" },

            { "ReasonStartup", "Startup" },
            { "ReasonMainScreen", "Returned to main screen" },
            { "ReasonSwitchedMain", "Switched to main screen" },
            { "ReasonWake", "Woke from sleep/hibernate" },
            { "ReasonManual", "Manual" },

            { "LogStarted", "Application started. Monitoring: " },
            { "LogRefreshed", "Refreshed display list." },
            { "LogStartupEnabled", "Enabled Start with Windows." },
            { "LogStartupDisabled", "Disabled Start with Windows." },
            { "LogStartupFailed", "Failed to update Windows startup entry: " },
            { "LogPathUpdated", "Updated Sunshine log path to: " },
            { "LogConnected", "[Sunshine] Client connected detected." },
            { "LogDisconnected", "[Sunshine] Client disconnected detected." },
            { "LogPausedSkipSwitch", "Auto-switch is paused; skipping switch." },
            { "LogPausedSkipRestore", "Auto-switch is paused; skipping restore." },
            { "LogNoActiveSwitch", "No auto-switch was active for this session; skipping restore." },
            { "LogReset", "[Sunshine] Log rotated or service restarted." },
            { "LogResetRestore", "Restoring display setup after Sunshine session ended/restarted." },
            { "LogSnapshotSaved", "Saved pre-stream snapshot: " },
            { "LogNoSnapshot", "No saved snapshot available to restore." },
            { "LogWake", "[Power] System resumed from sleep/hibernate ({0})." },
            { "LogAudioTimeout", "[Audio - {0}] Timed out waiting for '{1}' to become active." },

            { "NotifySwitchedTitle", "Switched to Second Screen" },
            { "NotifySwitchFailTitle", "Display Switch Skipped / Failed" },
            { "NotifyRestoredTitle", "Display Restored" },
            { "NotifyRestoreFailTitle", "Display Restore Failed" },
            { "DialogSelectLog", "Select sunshine.log" },
            { "DialogLogFilter", "Log files (*.log)|*.log|All files (*.*)|*.*" }
        };

        private static readonly Dictionary<string, string> CantoneseStrings = new Dictionary<string, string>
        {
            { "AppTitle", "Sunshine 螢幕切換助手" },
            { "AppSubtitle", "當 Sunshine 遠端連線時自動切換去第二個螢幕，斷線時自動還原" },
            { "LanguageLabel", "語言：" },
            { "BadgeIdle", "監察中" },
            { "BadgeStreaming", "串流中" },
            { "BadgePaused", "已暫停" },

            { "GroupStatus", "即時狀態" },
            { "EnableAutoSwitch", "啟用 Sunshine 遠端連線自動切換" },
            { "LabelSunshine", "Sunshine 狀態：" },
            { "LabelDisplay", "而家螢幕：" },
            { "LabelAudio", "而家音效：" },
            { "LabelSnapshot", "已儲存快照：" },
            { "Checking", "檢查緊..." },
            { "LogOk", "日誌正常" },
            { "LogMissing", "搵唔到日誌" },
            { "NoPlayback", "無作用中嘅播放裝置" },
            { "SnapshotNone", "無（切換前會自動記低原本設定）" },
            { "DetectedCount", "偵測到 {0} 個" },

            { "GroupRules", "切換規則同偏好設定" },
            { "LabelOnConnect", "連線時動作：" },
            { "ConnectSecondOnly", "只用第二個螢幕 (Win+P -> 僅第二螢幕)" },
            { "ConnectExtend", "延伸顯示" },
            { "ConnectSpecific", "只用指定螢幕" },
            { "LabelTargetDisplay", "目標螢幕：" },
            { "LabelOnDisconnect", "斷線時動作：" },
            { "DisconnectRestore", "自動還原之前嘅螢幕設定" },
            { "DisconnectPcOnly", "只用電腦主螢幕 (Win+P -> 僅電腦螢幕)" },
            { "DisconnectExtend", "延伸顯示" },
            { "LabelDelay", "切換延遲 (毫秒)：" },
            { "LabelLogPath", "Sunshine 日誌：" },
            { "Browse", "瀏覽..." },
            { "RestoreOnlyIfSwitched", "只係由自動切換改過先喺斷線時還原" },
            { "ShowNotifications", "顯示系統匣通知" },
            { "StartMinimized", "啟動時縮細到系統匣" },
            { "StartWithWindows", "開機自動啟動" },
            { "TrayTip", "提示：撳右上角關閉會縮細到系統匣繼續監察；要完全結束請撳「結束程式」。" },

            { "GroupAudio", "主螢幕音效輸出" },
            { "LabelMainAudio", "主音效裝置：" },
            { "SwitchAudioNow", "即刻切換音效" },
            { "SwitchAudioStartup", "開機／開程式時自動切換音效" },
            { "SwitchAudioMainScreen", "返去主螢幕時自動切換音效" },
            { "SwitchAudioWake", "由睡眠／休眠喚醒時自動切換音效" },
            { "SetVolume", "切換時順便設定音量 (%)：" },

            { "BtnTestSwitch", "測試：切換去第二螢幕" },
            { "BtnTestRestore", "測試：還原之前設定" },
            { "BtnRefresh", "重新整理螢幕" },
            { "BtnHideTray", "縮細到系統匣" },
            { "BtnExit", "結束程式" },

            { "GroupLog", "操作紀錄" },
            { "BtnClearLog", "清除紀錄" },

            { "TrayStatusPrefix", "狀態：" },
            { "TraySecondScreenActive", "（第二螢幕使用中）" },
            { "TrayAutoSwitchEnabled", "啟用自動切換" },
            { "TraySwitchNow", "即刻切換去第二個螢幕" },
            { "TrayRestoreNow", "即刻還原之前螢幕" },
            { "TrayAudioNow", "即刻切換返主音效裝置" },
            { "TrayOpen", "打開視窗" },
            { "TrayExit", "結束" },
            { "TrayStillRunning", "程式仲喺系統匣度監察緊 Sunshine。" },

            { "TopoInternal", "僅電腦螢幕 (Internal)" },
            { "TopoClone", "同步顯示 (Clone)" },
            { "TopoExtend", "延伸 (Extend)" },
            { "TopoExternal", "僅第二個螢幕 (External)" },
            { "TopoUnknown", "自訂／未知" },

            { "ReasonStartup", "啟動" },
            { "ReasonMainScreen", "返去主螢幕" },
            { "ReasonSwitchedMain", "已切返主螢幕" },
            { "ReasonWake", "睡眠／休眠喚醒" },
            { "ReasonManual", "手動" },

            { "LogStarted", "程式已啟動，監察緊：" },
            { "LogRefreshed", "已重新整理螢幕清單。" },
            { "LogStartupEnabled", "已開啟開機自動啟動。" },
            { "LogStartupDisabled", "已關閉開機自動啟動。" },
            { "LogStartupFailed", "更新開機啟動設定失敗：" },
            { "LogPathUpdated", "已更新 Sunshine 日誌路徑：" },
            { "LogConnected", "[Sunshine] 偵測到遠端連線。" },
            { "LogDisconnected", "[Sunshine] 偵測到遠端斷線。" },
            { "LogPausedSkipSwitch", "自動切換已暫停，略過切換。" },
            { "LogPausedSkipRestore", "自動切換已暫停，略過還原。" },
            { "LogNoActiveSwitch", "今次連線冇做過自動切換，略過還原。" },
            { "LogReset", "[Sunshine] 日誌已重設或服務重新啟動。" },
            { "LogResetRestore", "偵測到 Sunshine 服務重啟，還原原本螢幕設定。" },
            { "LogSnapshotSaved", "已儲存串流前螢幕快照：" },
            { "LogNoSnapshot", "冇已儲存嘅螢幕快照可以還原。" },
            { "LogWake", "[電源] 系統已由睡眠／休眠喚醒 ({0})。" },
            { "LogAudioTimeout", "[音效 - {0}] 等候 '{1}' 裝置就緒逾時。" },

            { "NotifySwitchedTitle", "已切換去第二個螢幕" },
            { "NotifySwitchFailTitle", "螢幕切換略過／失敗" },
            { "NotifyRestoredTitle", "已還原螢幕設定" },
            { "NotifyRestoreFailTitle", "還原螢幕失敗" },
            { "DialogSelectLog", "選擇 sunshine.log" },
            { "DialogLogFilter", "日誌檔 (*.log)|*.log|所有檔案 (*.*)|*.*" }
        };

        private static readonly Dictionary<string, string> TraditionalChineseStrings = new Dictionary<string, string>
        {
            { "AppTitle", "Sunshine 螢幕切換工具" },
            { "AppSubtitle", "Sunshine 遠端連線時自動切換至第二螢幕，斷線時自動還原設定" },
            { "LanguageLabel", "語言：" },
            { "BadgeIdle", "監控中" },
            { "BadgeStreaming", "串流中" },
            { "BadgePaused", "已暫停" },

            { "GroupStatus", "即時狀態" },
            { "EnableAutoSwitch", "啟用 Sunshine 遠端連線自動切換" },
            { "LabelSunshine", "Sunshine 狀態：" },
            { "LabelDisplay", "目前顯示：" },
            { "LabelAudio", "目前音訊：" },
            { "LabelSnapshot", "已儲存快照：" },
            { "Checking", "檢查中..." },
            { "LogOk", "日誌正常" },
            { "LogMissing", "找不到日誌" },
            { "NoPlayback", "無使用中的播放裝置" },
            { "SnapshotNone", "無（切換前會自動記錄目前設定）" },
            { "DetectedCount", "偵測到 {0} 個" },

            { "GroupRules", "切換規則與偏好設定" },
            { "LabelOnConnect", "連線時動作：" },
            { "ConnectSecondOnly", "僅第二螢幕 (Win+P -> 外部顯示器)" },
            { "ConnectExtend", "延伸顯示器" },
            { "ConnectSpecific", "僅使用指定顯示器" },
            { "LabelTargetDisplay", "目標顯示器：" },
            { "LabelOnDisconnect", "斷線時動作：" },
            { "DisconnectRestore", "還原先前的顯示器設定" },
            { "DisconnectPcOnly", "僅電腦螢幕 (Win+P -> 內部顯示器)" },
            { "DisconnectExtend", "延伸顯示器" },
            { "LabelDelay", "切換延遲 (毫秒)：" },
            { "LabelLogPath", "Sunshine 日誌：" },
            { "Browse", "瀏覽..." },
            { "RestoreOnlyIfSwitched", "僅在自動切換曾執行時於斷線後還原" },
            { "ShowNotifications", "顯示系統匣通知" },
            { "StartMinimized", "啟動時最小化至系統匣" },
            { "StartWithWindows", "開機時自動啟動" },
            { "TrayTip", "提示：關閉此視窗會最小化至系統匣繼續監控；若要完全結束請按「結束程式」。" },

            { "GroupAudio", "主螢幕音訊輸出" },
            { "LabelMainAudio", "主音訊裝置：" },
            { "SwitchAudioNow", "立即切換音訊" },
            { "SwitchAudioStartup", "電腦／程式啟動時自動切換音訊" },
            { "SwitchAudioMainScreen", "返回主螢幕時自動切換音訊" },
            { "SwitchAudioWake", "從睡眠／休眠喚醒時自動切換音訊" },
            { "SetVolume", "切換時同時設定音量 (%)：" },

            { "BtnTestSwitch", "測試：切換至第二螢幕" },
            { "BtnTestRestore", "測試：還原先前的設定" },
            { "BtnRefresh", "重新整理顯示器" },
            { "BtnHideTray", "隱藏至系統匣" },
            { "BtnExit", "結束程式" },

            { "GroupLog", "活動紀錄" },
            { "BtnClearLog", "清除紀錄" },

            { "TrayStatusPrefix", "狀態：" },
            { "TraySecondScreenActive", "（第二螢幕使用中）" },
            { "TrayAutoSwitchEnabled", "啟用自動切換" },
            { "TraySwitchNow", "立即切換至第二螢幕" },
            { "TrayRestoreNow", "還原先前顯示設定" },
            { "TrayAudioNow", "立即切換至主音訊裝置" },
            { "TrayOpen", "開啟視窗" },
            { "TrayExit", "結束" },
            { "TrayStillRunning", "程式仍在系統匣中執行並監控 Sunshine。" },

            { "TopoInternal", "僅電腦螢幕 (Internal)" },
            { "TopoClone", "同步顯示 (Clone)" },
            { "TopoExtend", "延伸 (Extend)" },
            { "TopoExternal", "僅第二螢幕 (External)" },
            { "TopoUnknown", "自訂／未知" },

            { "ReasonStartup", "啟動" },
            { "ReasonMainScreen", "返回主螢幕" },
            { "ReasonSwitchedMain", "已切換回主螢幕" },
            { "ReasonWake", "睡眠／休眠喚醒" },
            { "ReasonManual", "手動" },

            { "LogStarted", "程式已啟動，正在監控：" },
            { "LogRefreshed", "已重新整理顯示器清單。" },
            { "LogStartupEnabled", "已啟用開機自動啟動。" },
            { "LogStartupDisabled", "已停用開機自動啟動。" },
            { "LogStartupFailed", "更新開機啟動設定失敗：" },
            { "LogPathUpdated", "已更新 Sunshine 日誌路徑：" },
            { "LogConnected", "[Sunshine] 偵測到用戶端連線。" },
            { "LogDisconnected", "[Sunshine] 偵測到用戶端斷線。" },
            { "LogPausedSkipSwitch", "自動切換已暫停，略過切換。" },
            { "LogPausedSkipRestore", "自動切換已暫停，略過還原。" },
            { "LogNoActiveSwitch", "此次連線未執行過自動切換，略過還原。" },
            { "LogReset", "[Sunshine] 日誌已重設或服務重新啟動。" },
            { "LogResetRestore", "偵測到 Sunshine 服務重新啟動，正在還原顯示器設定。" },
            { "LogSnapshotSaved", "已儲存串流前顯示快照：" },
            { "LogNoSnapshot", "沒有可還原的顯示快照。" },
            { "LogWake", "[電源] 系統已從睡眠／休眠喚醒 ({0})。" },
            { "LogAudioTimeout", "[音訊 - {0}] 等待 '{1}' 裝置就緒逾時。" },

            { "NotifySwitchedTitle", "已切換至第二螢幕" },
            { "NotifySwitchFailTitle", "顯示器切換略過／失敗" },
            { "NotifyRestoredTitle", "已還原顯示設定" },
            { "NotifyRestoreFailTitle", "顯示設定還原失敗" },
            { "DialogSelectLog", "選擇 sunshine.log" },
            { "DialogLogFilter", "日誌檔 (*.log)|*.log|所有檔案 (*.*)|*.*" }
        };
    }
}
