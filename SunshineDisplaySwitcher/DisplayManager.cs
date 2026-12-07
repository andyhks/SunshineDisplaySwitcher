using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace SunshineDisplaySwitcher
{
    public enum DisplayTopology
    {
        Unknown = 0,
        Internal = 0x00000001,
        Clone = 0x00000002,
        Extend = 0x00000004,
        External = 0x00000008
    }

    public enum ConnectAction
    {
        SecondScreenOnly = 0,
        ExtendDisplays = 1,
        SpecificDisplayOnly = 2
    }

    public enum DisconnectAction
    {
        RestorePrevious = 0,
        PcScreenOnly = 1,
        ExtendDisplays = 2
    }

    public class DisplayInfoItem
    {
        public string FriendlyName { get; set; }
        public string GdiDeviceName { get; set; }
        public string DevicePath { get; set; }
        public bool IsActive { get; set; }
        public bool IsPrimary { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public uint AdapterLowPart { get; set; }
        public int AdapterHighPart { get; set; }
        public uint SourceId { get; set; }
        public uint TargetId { get; set; }

        public string DisplayLabel
        {
            get
            {
                string name = string.IsNullOrEmpty(FriendlyName) ? "Generic Display" : FriendlyName;
                string gdi = string.IsNullOrEmpty(GdiDeviceName) ? "" : " (" + GdiDeviceName + ")";
                if (IsActive && Width > 0 && Height > 0)
                {
                    return name + gdi + " - " + Width + "x" + Height + (IsPrimary ? " [Primary]" : " [Active]");
                }
                return name + gdi + (IsActive ? " [Active]" : " [Inactive]");
            }
        }

        public override string ToString()
        {
            return DisplayLabel;
        }
    }

    public class DisplaySnapshot
    {
        public DateTime CapturedAtUtc { get; set; }
        public DisplayTopology Topology { get; set; }
        public uint PathCount { get; set; }
        public uint ModeCount { get; set; }
        public string PathsBase64 { get; set; }
        public string ModesBase64 { get; set; }
        public string Summary { get; set; }
    }

    public class DisplayActionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int Win32ErrorCode { get; set; }
    }

    public static class DisplayManager
    {
        private const int ERROR_SUCCESS = 0;
        private const int ERROR_INSUFFICIENT_BUFFER = 122;

        private const uint QDC_ALL_PATHS = 0x00000001;
        private const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
        private const uint QDC_DATABASE_CURRENT = 0x00000004;
        private const uint QDC_VIRTUAL_MODE_AWARE = 0x00000010;

        private const uint SDC_TOPOLOGY_INTERNAL = 0x00000001;
        private const uint SDC_TOPOLOGY_CLONE = 0x00000002;
        private const uint SDC_TOPOLOGY_EXTEND = 0x00000004;
        private const uint SDC_TOPOLOGY_EXTERNAL = 0x00000008;
        private const uint SDC_APPLY = 0x00000080;
        private const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x00000020;
        private const uint SDC_SAVE_TO_DATABASE = 0x00000200;
        private const uint SDC_ALLOW_CHANGES = 0x00000400;
        private const uint SDC_VIRTUAL_MODE_AWARE = 0x00020000;

        private const uint DISPLAYCONFIG_PATH_ACTIVE = 0x00000001;
        private const uint DISPLAYCONFIG_PATH_MODE_IDX_INVALID = 0xFFFFFFFF;

        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;
        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;

        private const uint DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE = 1;

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_RATIONAL
        {
            public uint Numerator;
            public uint Denominator;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_2DREGION
        {
            public uint cx;
            public uint cy;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_VIDEO_SIGNAL_INFO
        {
            public ulong pixelRate;
            public DISPLAYCONFIG_RATIONAL hSyncFreq;
            public DISPLAYCONFIG_RATIONAL vSyncFreq;
            public DISPLAYCONFIG_2DREGION activeSize;
            public DISPLAYCONFIG_2DREGION totalSize;
            public uint videoStandard;
            public uint scanLineOrdering;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public DISPLAYCONFIG_RATIONAL refreshRate;
            public uint scanLineOrdering;
            [MarshalAs(UnmanagedType.Bool)]
            public bool targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Explicit, Size = 64)]
        private struct DISPLAYCONFIG_MODE_INFO
        {
            [FieldOffset(0)]
            public uint infoType;
            [FieldOffset(4)]
            public uint id;
            [FieldOffset(8)]
            public LUID adapterId;
            [FieldOffset(16)]
            public DISPLAYCONFIG_VIDEO_SIGNAL_INFO targetVideoSignalInfo;
            [FieldOffset(16)]
            public uint width;
            [FieldOffset(20)]
            public uint height;
            [FieldOffset(24)]
            public uint pixelFormat;
            [FieldOffset(28)]
            public int positionX;
            [FieldOffset(32)]
            public int positionY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public uint type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string viewGdiDeviceName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint flags;
            public uint outputTechnology;
            public ushort edidManufactureId;
            public ushort edidProductCodeId;
            public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string monitorDevicePath;
        }

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(
            uint flags,
            out uint numPathArrayElements,
            out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(
            uint flags,
            ref uint numPathArrayElements,
            [Out] DISPLAYCONFIG_PATH_INFO[] pathArray,
            ref uint numModeInfoArrayElements,
            [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
            out uint currentTopologyId);

        [DllImport("user32.dll", EntryPoint = "QueryDisplayConfig")]
        private static extern int QueryDisplayConfigIntPtr(
            uint flags,
            ref uint numPathArrayElements,
            [Out] DISPLAYCONFIG_PATH_INFO[] pathArray,
            ref uint numModeInfoArrayElements,
            [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
            IntPtr currentTopologyId);

        [DllImport("user32.dll")]
        private static extern int SetDisplayConfig(
            uint numPathArrayElements,
            [In] DISPLAYCONFIG_PATH_INFO[] pathArray,
            uint numModeInfoArrayElements,
            [In] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
            uint flags);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(
            ref DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(
            ref DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

        public static DisplayTopology GetCurrentTopology()
        {
            uint pathCount;
            uint modeCount;
            int status = GetDisplayConfigBufferSizes(QDC_DATABASE_CURRENT, out pathCount, out modeCount);
            if (status != ERROR_SUCCESS)
            {
                return DisplayTopology.Unknown;
            }

            DISPLAYCONFIG_PATH_INFO[] paths = new DISPLAYCONFIG_PATH_INFO[Math.Max(1u, pathCount)];
            DISPLAYCONFIG_MODE_INFO[] modes = new DISPLAYCONFIG_MODE_INFO[Math.Max(1u, modeCount)];
            uint topologyId;
            status = QueryDisplayConfig(QDC_DATABASE_CURRENT, ref pathCount, paths, ref modeCount, modes, out topologyId);
            if (status != ERROR_SUCCESS)
            {
                return DisplayTopology.Unknown;
            }

            if (topologyId == (uint)DisplayTopology.Internal) return DisplayTopology.Internal;
            if (topologyId == (uint)DisplayTopology.Clone) return DisplayTopology.Clone;
            if (topologyId == (uint)DisplayTopology.Extend) return DisplayTopology.Extend;
            if (topologyId == (uint)DisplayTopology.External) return DisplayTopology.External;
            return DisplayTopology.Unknown;
        }

        public static string FormatTopologyName(DisplayTopology topology)
        {
            switch (topology)
            {
                case DisplayTopology.Internal: return "PC screen only (Internal)";
                case DisplayTopology.Clone: return "Duplicate (Clone)";
                case DisplayTopology.Extend: return "Extend";
                case DisplayTopology.External: return "Second screen only (External)";
                default: return "Custom / Unknown";
            }
        }

        public static List<DisplayInfoItem> GetDisplays()
        {
            var results = new List<DisplayInfoItem>();
            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            int status = QueryPathsAndModes(QDC_ALL_PATHS, out paths, out modes);
            if (status != ERROR_SUCCESS || paths == null)
            {
                return results;
            }

            var seenTargets = new HashSet<string>();

            // Check active paths first so we prefer active descriptors for a target
            for (int pass = 0; pass < 2; pass++)
            {
                bool wantActive = (pass == 0);
                for (int i = 0; i < paths.Length; i++)
                {
                    var path = paths[i];
                    bool isActive = (path.flags & DISPLAYCONFIG_PATH_ACTIVE) != 0;
                    if (isActive != wantActive) continue;
                    if (!path.targetInfo.targetAvailable) continue;

                    string targetKey = path.targetInfo.adapterId.HighPart + ":" + path.targetInfo.adapterId.LowPart + ":" + path.targetInfo.id;
                    if (seenTargets.Contains(targetKey)) continue;
                    seenTargets.Add(targetKey);

                    string friendlyName = GetTargetFriendlyName(path.targetInfo.adapterId, path.targetInfo.id);
                    string devicePath = GetTargetDevicePath(path.targetInfo.adapterId, path.targetInfo.id);
                    string gdiName = GetSourceGdiName(path.sourceInfo.adapterId, path.sourceInfo.id);

                    int width = 0;
                    int height = 0;
                    bool isPrimary = false;

                    uint srcIdx = path.sourceInfo.modeInfoIdx;
                    if (isActive && srcIdx != DISPLAYCONFIG_PATH_MODE_IDX_INVALID && modes != null && srcIdx < modes.Length)
                    {
                        var mode = modes[srcIdx];
                        if (mode.infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE)
                        {
                            width = (int)mode.width;
                            height = (int)mode.height;
                            isPrimary = (mode.positionX == 0 && mode.positionY == 0);
                        }
                    }

                    results.Add(new DisplayInfoItem
                    {
                        FriendlyName = friendlyName,
                        GdiDeviceName = gdiName,
                        DevicePath = devicePath,
                        IsActive = isActive,
                        IsPrimary = isPrimary,
                        Width = width,
                        Height = height,
                        AdapterLowPart = path.targetInfo.adapterId.LowPart,
                        AdapterHighPart = path.targetInfo.adapterId.HighPart,
                        SourceId = path.sourceInfo.id,
                        TargetId = path.targetInfo.id
                    });
                }
            }

            return results;
        }

        public static DisplaySnapshot CaptureSnapshot()
        {
            DisplayTopology topology = GetCurrentTopology();
            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            int status = QueryPathsAndModes(QDC_ONLY_ACTIVE_PATHS | QDC_VIRTUAL_MODE_AWARE, out paths, out modes);
            if (status != ERROR_SUCCESS)
            {
                status = QueryPathsAndModes(QDC_ONLY_ACTIVE_PATHS, out paths, out modes);
            }

            var displays = GetDisplays();
            var activeNames = new List<string>();
            foreach (var d in displays)
            {
                if (d.IsActive)
                {
                    activeNames.Add(string.IsNullOrEmpty(d.FriendlyName) ? d.GdiDeviceName : d.FriendlyName);
                }
            }

            string summary = FormatTopologyName(topology);
            if (activeNames.Count > 0)
            {
                summary += " [" + string.Join(", ", activeNames.ToArray()) + "]";
            }

            var snapshot = new DisplaySnapshot
            {
                CapturedAtUtc = DateTime.UtcNow,
                Topology = topology,
                Summary = summary
            };

            if (status == ERROR_SUCCESS && paths != null && modes != null)
            {
                snapshot.PathCount = (uint)paths.Length;
                snapshot.ModeCount = (uint)modes.Length;
                snapshot.PathsBase64 = Convert.ToBase64String(StructArrayToBytes(paths));
                snapshot.ModesBase64 = Convert.ToBase64String(StructArrayToBytes(modes));
            }

            return snapshot;
        }

        public static DisplayActionResult ApplyConnectAction(ConnectAction action, string targetDevicePath)
        {
            switch (action)
            {
                case ConnectAction.ExtendDisplays:
                    return ApplyTopology(DisplayTopology.Extend, "/extend");

                case ConnectAction.SpecificDisplayOnly:
                    if (!string.IsNullOrEmpty(targetDevicePath))
                    {
                        var specific = SwitchToSpecificDisplayOnly(targetDevicePath);
                        if (specific.Success)
                        {
                            return specific;
                        }
                        // If specific display wasn't found or failed, report clearly
                        return specific;
                    }
                    return ApplyTopology(DisplayTopology.External, "/external");

                case ConnectAction.SecondScreenOnly:
                default:
                    return ApplySecondScreenOnly();
            }
        }

        public static DisplayActionResult ApplyDisconnectAction(DisconnectAction action, DisplaySnapshot snapshot)
        {
            switch (action)
            {
                case DisconnectAction.PcScreenOnly:
                    return ApplyTopology(DisplayTopology.Internal, "/internal");

                case DisconnectAction.ExtendDisplays:
                    return ApplyTopology(DisplayTopology.Extend, "/extend");

                case DisconnectAction.RestorePrevious:
                default:
                    return RestoreSnapshot(snapshot);
            }
        }

        public static DisplayActionResult ApplySecondScreenOnly()
        {
            var displays = GetDisplays();
            if (displays.Count < 2)
            {
                return new DisplayActionResult
                {
                    Success = false,
                    Win32ErrorCode = 0,
                    Message = "Only " + displays.Count + " available display detected; cannot switch to a second screen."
                };
            }

            return ApplyTopology(DisplayTopology.External, "/external");
        }

        public static DisplayActionResult ApplyTopology(DisplayTopology topology, string displaySwitchArg)
        {
            if (topology == DisplayTopology.Unknown)
            {
                return new DisplayActionResult
                {
                    Success = false,
                    Message = "Cannot apply unknown display topology."
                };
            }

            int result = SetDisplayConfig(0, null, 0, null, SDC_APPLY | (uint)topology);
            if (result == ERROR_SUCCESS)
            {
                return new DisplayActionResult
                {
                    Success = true,
                    Win32ErrorCode = 0,
                    Message = "Switched display mode to " + FormatTopologyName(topology) + "."
                };
            }

            // Fallback via DisplaySwitch.exe if direct SDC_TOPOLOGY_* returned an error
            if (!string.IsNullOrEmpty(displaySwitchArg) && RunDisplaySwitch(displaySwitchArg))
            {
                return new DisplayActionResult
                {
                    Success = true,
                    Win32ErrorCode = 0,
                    Message = "Switched display mode to " + FormatTopologyName(topology) + " via DisplaySwitch."
                };
            }

            return new DisplayActionResult
            {
                Success = false,
                Win32ErrorCode = result,
                Message = "SetDisplayConfig(" + topology + ") failed with Win32 error " + result + "."
            };
        }

        public static DisplayActionResult SwitchToSpecificDisplayOnly(string targetDevicePath)
        {
            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            int status = QueryPathsAndModes(QDC_ALL_PATHS, out paths, out modes);
            if (status != ERROR_SUCCESS || paths == null)
            {
                return new DisplayActionResult
                {
                    Success = false,
                    Win32ErrorCode = status,
                    Message = "QueryDisplayConfig(QDC_ALL_PATHS) failed with error " + status + "."
                };
            }

            int matchIndex = -1;
            string matchedName = null;
            for (int i = 0; i < paths.Length; i++)
            {
                if (!paths[i].targetInfo.targetAvailable) continue;
                string devPath = GetTargetDevicePath(paths[i].targetInfo.adapterId, paths[i].targetInfo.id);
                if (string.Equals(devPath, targetDevicePath, StringComparison.OrdinalIgnoreCase))
                {
                    matchIndex = i;
                    matchedName = GetTargetFriendlyName(paths[i].targetInfo.adapterId, paths[i].targetInfo.id);
                    break;
                }
            }

            if (matchIndex < 0)
            {
                return new DisplayActionResult
                {
                    Success = false,
                    Message = "Target display was not found or is currently disconnected."
                };
            }

            var chosenPath = paths[matchIndex];
            chosenPath.flags = DISPLAYCONFIG_PATH_ACTIVE;
            chosenPath.sourceInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
            chosenPath.targetInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;

            var singlePath = new DISPLAYCONFIG_PATH_INFO[] { chosenPath };
            int setRes = SetDisplayConfig(
                1,
                singlePath,
                0,
                null,
                SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE);

            if (setRes == ERROR_SUCCESS)
            {
                return new DisplayActionResult
                {
                    Success = true,
                    Message = "Switched display to " + (string.IsNullOrEmpty(matchedName) ? "selected monitor" : matchedName) + " only."
                };
            }

            return new DisplayActionResult
            {
                Success = false,
                Win32ErrorCode = setRes,
                Message = "Failed to switch to selected monitor (Win32 error " + setRes + ")."
            };
        }

        public static DisplayActionResult RestoreSnapshot(DisplaySnapshot snapshot)
        {
            if (snapshot == null)
            {
                return new DisplayActionResult
                {
                    Success = false,
                    Message = "No saved display snapshot to restore."
                };
            }

            // 1. Prefer restoring via Windows CCD Topology Database first when topology is known,
            //    so Windows restores its exact saved DPI/refresh/positions cleanly even across hotplugs.
            if (snapshot.Topology != DisplayTopology.Unknown)
            {
                string switchArg = null;
                switch (snapshot.Topology)
                {
                    case DisplayTopology.Internal: switchArg = "/internal"; break;
                    case DisplayTopology.Clone: switchArg = "/clone"; break;
                    case DisplayTopology.Extend: switchArg = "/extend"; break;
                    case DisplayTopology.External: switchArg = "/external"; break;
                }

                int topoResult = SetDisplayConfig(0, null, 0, null, SDC_APPLY | (uint)snapshot.Topology);
                if (topoResult == ERROR_SUCCESS)
                {
                    return new DisplayActionResult
                    {
                        Success = true,
                        Message = "Restored previous display setup: " + FormatTopologyName(snapshot.Topology) + "."
                    };
                }

                // Try exact path+mode snapshot before DisplaySwitch fallback
                var exactResult = RestoreExactPathsAndModes(snapshot);
                if (exactResult.Success)
                {
                    return exactResult;
                }

                if (switchArg != null && RunDisplaySwitch(switchArg))
                {
                    return new DisplayActionResult
                    {
                        Success = true,
                        Message = "Restored previous display setup via DisplaySwitch (" + FormatTopologyName(snapshot.Topology) + ")."
                    };
                }

                return new DisplayActionResult
                {
                    Success = false,
                    Win32ErrorCode = topoResult,
                    Message = "Failed to restore display topology " + snapshot.Topology + " (Win32 error " + topoResult + ")."
                };
            }

            // 2. Custom topology: restore exact paths & modes
            return RestoreExactPathsAndModes(snapshot);
        }

        private static DisplayActionResult RestoreExactPathsAndModes(DisplaySnapshot snapshot)
        {
            if (string.IsNullOrEmpty(snapshot.PathsBase64) || snapshot.PathCount == 0)
            {
                return new DisplayActionResult
                {
                    Success = false,
                    Message = "Snapshot does not contain valid path data."
                };
            }

            try
            {
                byte[] pathBytes = Convert.FromBase64String(snapshot.PathsBase64);
                byte[] modeBytes = string.IsNullOrEmpty(snapshot.ModesBase64)
                    ? new byte[0]
                    : Convert.FromBase64String(snapshot.ModesBase64);

                DISPLAYCONFIG_PATH_INFO[] paths = BytesToStructArray<DISPLAYCONFIG_PATH_INFO>(pathBytes, (int)snapshot.PathCount);
                DISPLAYCONFIG_MODE_INFO[] modes = snapshot.ModeCount > 0
                    ? BytesToStructArray<DISPLAYCONFIG_MODE_INFO>(modeBytes, (int)snapshot.ModeCount)
                    : null;

                uint flags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE | SDC_VIRTUAL_MODE_AWARE;
                int res = SetDisplayConfig((uint)paths.Length, paths, modes != null ? (uint)modes.Length : 0u, modes, flags);
                if (res != ERROR_SUCCESS)
                {
                    // Retry without SDC_VIRTUAL_MODE_AWARE
                    flags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE;
                    res = SetDisplayConfig((uint)paths.Length, paths, modes != null ? (uint)modes.Length : 0u, modes, flags);
                }

                if (res == ERROR_SUCCESS)
                {
                    return new DisplayActionResult
                    {
                        Success = true,
                        Message = "Restored exact previous display paths and modes."
                    };
                }

                return new DisplayActionResult
                {
                    Success = false,
                    Win32ErrorCode = res,
                    Message = "Exact display path restore failed (Win32 error " + res + ")."
                };
            }
            catch (Exception ex)
            {
                return new DisplayActionResult
                {
                    Success = false,
                    Message = "Snapshot restore exception: " + ex.Message
                };
            }
        }

        private static bool RunDisplaySwitch(string arg)
        {
            try
            {
                string sysPath = Environment.GetFolderPath(Environment.SpecialFolder.System);
                string exe = System.IO.Path.Combine(sysPath, "DisplaySwitch.exe");
                if (!System.IO.File.Exists(exe)) exe = "DisplaySwitch.exe";

                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = arg,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var proc = Process.Start(psi))
                {
                    if (proc != null)
                    {
                        proc.WaitForExit(5000);
                        return proc.ExitCode == 0;
                    }
                }
            }
            catch
            {
                // Ignore fallback launch failure
            }
            return false;
        }

        private static int QueryPathsAndModes(uint flags, out DISPLAYCONFIG_PATH_INFO[] paths, out DISPLAYCONFIG_MODE_INFO[] modes)
        {
            paths = null;
            modes = null;

            for (int attempt = 0; attempt < 3; attempt++)
            {
                uint pathCount;
                uint modeCount;
                int status = GetDisplayConfigBufferSizes(flags, out pathCount, out modeCount);
                if (status != ERROR_SUCCESS)
                {
                    return status;
                }

                paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                status = QueryDisplayConfigIntPtr(flags, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
                if (status == ERROR_SUCCESS)
                {
                    if (pathCount < paths.Length) Array.Resize(ref paths, (int)pathCount);
                    if (modeCount < modes.Length) Array.Resize(ref modes, (int)modeCount);
                    return ERROR_SUCCESS;
                }
                if (status != ERROR_INSUFFICIENT_BUFFER)
                {
                    return status;
                }
            }

            return ERROR_INSUFFICIENT_BUFFER;
        }

        private static string GetTargetFriendlyName(LUID adapterId, uint targetId)
        {
            var req = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
            req.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
            req.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
            req.header.adapterId = adapterId;
            req.header.id = targetId;

            if (DisplayConfigGetDeviceInfo(ref req) == ERROR_SUCCESS)
            {
                return (req.monitorFriendlyDeviceName ?? "").Trim();
            }
            return "";
        }

        private static string GetTargetDevicePath(LUID adapterId, uint targetId)
        {
            var req = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
            req.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
            req.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
            req.header.adapterId = adapterId;
            req.header.id = targetId;

            if (DisplayConfigGetDeviceInfo(ref req) == ERROR_SUCCESS)
            {
                return (req.monitorDevicePath ?? "").Trim();
            }
            return "";
        }

        private static string GetSourceGdiName(LUID adapterId, uint sourceId)
        {
            var req = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
            req.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
            req.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME));
            req.header.adapterId = adapterId;
            req.header.id = sourceId;

            if (DisplayConfigGetDeviceInfo(ref req) == ERROR_SUCCESS)
            {
                return (req.viewGdiDeviceName ?? "").Trim();
            }
            return "";
        }

        private static byte[] StructArrayToBytes<T>(T[] items) where T : struct
        {
            int size = Marshal.SizeOf(typeof(T));
            byte[] buffer = new byte[size * items.Length];
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                for (int i = 0; i < items.Length; i++)
                {
                    Marshal.StructureToPtr(items[i], ptr, false);
                    Marshal.Copy(ptr, buffer, i * size, size);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
            return buffer;
        }

        private static T[] BytesToStructArray<T>(byte[] buffer, int count) where T : struct
        {
            int size = Marshal.SizeOf(typeof(T));
            T[] items = new T[count];
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    Marshal.Copy(buffer, i * size, ptr, size);
                    items[i] = (T)Marshal.PtrToStructure(ptr, typeof(T));
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
            return items;
        }
    }
}
