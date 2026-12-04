using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace SunshineDisplaySwitcher
{
    public class AudioDeviceItem
    {
        public string Id { get; set; }
        public string FriendlyName { get; set; }
        public bool IsDefault { get; set; }

        public string DisplayLabel
        {
            get
            {
                string name = string.IsNullOrEmpty(FriendlyName) ? Id : FriendlyName;
                return IsDefault ? name + " [Default]" : name;
            }
        }

        public override string ToString()
        {
            return DisplayLabel;
        }
    }

    public class AudioActionResult
    {
        public bool Success { get; set; }
        public bool DeviceNotReady { get; set; }
        public string MatchedDeviceName { get; set; }
        public string MatchedDeviceId { get; set; }
        public string Message { get; set; }
    }

    public static class AudioManager
    {
        private const int EDataFlow_eRender = 0;
        private const int DEVICE_STATE_ACTIVE = 1;
        private const int STGM_READ = 0;
        private const int CLSCTX_ALL = 23;
        private const ushort VT_LPWSTR = 31;

        private static readonly Guid PKEY_Device_FriendlyName_FmtId = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0");
        private const uint PKEY_Device_FriendlyName_Pid = 14;

        private static Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom
        {
        }

        [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
        private class PolicyConfigClientCom
        {
        }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
        }

        [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig]
            int GetCount(out uint pcDevices);
            [PreserveSig]
            int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig]
            int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
            [PreserveSig]
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig]
            int GetCount(out uint cProps);
            [PreserveSig]
            int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig]
            int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        }

        [Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            [PreserveSig] int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
            [PreserveSig] int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
            [PreserveSig] int ResetDeviceFormat(string pszDeviceName);
            [PreserveSig] int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
            [PreserveSig] int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
            [PreserveSig] int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
            [PreserveSig] int GetShareMode(string pszDeviceName, IntPtr pMode);
            [PreserveSig] int SetShareMode(string pszDeviceName, IntPtr mode);
            [PreserveSig] int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
            [PreserveSig] int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int role);
            [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [MarshalAs(UnmanagedType.Bool)] bool bVisible);
        }

        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr pNotify);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr pNotify);
            [PreserveSig] int GetChannelCount(out uint pnChannelCount);
            [PreserveSig] int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
            [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
            [PreserveSig] int GetMasterVolumeLevel(out float pfLevelDB);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
            [PreserveSig] int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
            [PreserveSig] int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
            [PreserveSig] int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            [PreserveSig] int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPVARIANT
        {
            public ushort vt;
            public ushort r1;
            public ushort r2;
            public ushort r3;
            public IntPtr p;
            public IntPtr p2;
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        public static List<AudioDeviceItem> GetActivePlaybackDevices()
        {
            var list = new List<AudioDeviceItem>();
            IMMDeviceEnumerator enumerator = null;
            IMMDeviceCollection collection = null;

            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                string defaultId = GetDefaultDeviceIdInternal(enumerator);

                if (enumerator.EnumAudioEndpoints(EDataFlow_eRender, DEVICE_STATE_ACTIVE, out collection) != 0 || collection == null)
                {
                    return list;
                }

                uint count;
                if (collection.GetCount(out count) != 0)
                {
                    return list;
                }

                for (uint i = 0; i < count; i++)
                {
                    IMMDevice dev;
                    if (collection.Item(i, out dev) == 0 && dev != null)
                    {
                        try
                        {
                            string id;
                            if (dev.GetId(out id) == 0 && !string.IsNullOrEmpty(id))
                            {
                                string name = GetFriendlyName(dev);
                                list.Add(new AudioDeviceItem
                                {
                                    Id = id,
                                    FriendlyName = string.IsNullOrEmpty(name) ? id : name,
                                    IsDefault = string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase)
                                });
                            }
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(dev);
                        }
                    }
                }
            }
            catch
            {
                // Return partial/empty list if audio subsystem is unavailable
            }
            finally
            {
                if (collection != null) Marshal.ReleaseComObject(collection);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }

            return list;
        }

        public static AudioDeviceItem GetDefaultPlaybackDevice()
        {
            var devices = GetActivePlaybackDevices();
            foreach (var d in devices)
            {
                if (d.IsDefault) return d;
            }
            return null;
        }

        public static AudioDeviceItem FindDefaultPreferredR27U81OrCurrent()
        {
            var devices = GetActivePlaybackDevices();
            foreach (var d in devices)
            {
                if (!string.IsNullOrEmpty(d.FriendlyName) &&
                    d.FriendlyName.IndexOf("R27U81", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    d.FriendlyName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return d;
                }
            }
            foreach (var d in devices)
            {
                if (d.IsDefault) return d;
            }
            return devices.Count > 0 ? devices[0] : null;
        }

        public static AudioDeviceItem FindMatchingDevice(List<AudioDeviceItem> devices, string preferredId, string preferredName)
        {
            if (devices == null || devices.Count == 0) return null;

            // 1. Exact ID match
            if (!string.IsNullOrEmpty(preferredId))
            {
                foreach (var d in devices)
                {
                    if (string.Equals(d.Id, preferredId, StringComparison.OrdinalIgnoreCase))
                    {
                        return d;
                    }
                }
            }

            // 2. Exact friendly name match
            if (!string.IsNullOrEmpty(preferredName))
            {
                foreach (var d in devices)
                {
                    if (string.Equals(d.FriendlyName, preferredName, StringComparison.OrdinalIgnoreCase))
                    {
                        return d;
                    }
                }

                // 3. Partial match (handles monitor port/EDID GUID changes)
                string prefix = preferredName;
                int parenIdx = preferredName.IndexOf('(');
                if (parenIdx > 0)
                {
                    prefix = preferredName.Substring(0, parenIdx).Trim();
                }

                if (!string.IsNullOrEmpty(prefix))
                {
                    foreach (var d in devices)
                    {
                        if (!string.IsNullOrEmpty(d.FriendlyName) &&
                            d.FriendlyName.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (preferredName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) < 0 ||
                                d.FriendlyName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                return d;
                            }
                        }
                    }
                }
            }

            return null;
        }

        public static AudioActionResult SwitchDefaultPlaybackDevice(string preferredId, string preferredName, int? volumePercent)
        {
            var devices = GetActivePlaybackDevices();
            var match = FindMatchingDevice(devices, preferredId, preferredName);
            if (match == null)
            {
                return new AudioActionResult
                {
                    Success = false,
                    DeviceNotReady = true,
                    Message = "Audio device '" + (string.IsNullOrEmpty(preferredName) ? preferredId : preferredName) + "' is not active yet."
                };
            }

            IPolicyConfig policy = null;
            try
            {
                policy = (IPolicyConfig)new PolicyConfigClientCom();
                int hr0 = policy.SetDefaultEndpoint(match.Id, 0); // eConsole
                int hr1 = policy.SetDefaultEndpoint(match.Id, 1); // eMultimedia
                int hr2 = policy.SetDefaultEndpoint(match.Id, 2); // eCommunications

                if (hr0 != 0 || hr1 != 0 || hr2 != 0)
                {
                    return new AudioActionResult
                    {
                        Success = false,
                        Message = "Failed to switch default audio device (HRESULT: " + hr0 + ", " + hr1 + ", " + hr2 + ")."
                    };
                }

                string volumeNote = "";
                if (volumePercent.HasValue)
                {
                    int pct = Math.Max(0, Math.Min(100, volumePercent.Value));
                    if (SetDeviceVolume(match.Id, pct))
                    {
                        volumeNote = " (volume set to " + pct + "%)";
                    }
                }

                return new AudioActionResult
                {
                    Success = true,
                    MatchedDeviceId = match.Id,
                    MatchedDeviceName = match.FriendlyName,
                    Message = "Switched default audio output to " + match.FriendlyName + volumeNote + "."
                };
            }
            catch (Exception ex)
            {
                return new AudioActionResult
                {
                    Success = false,
                    Message = "Audio switch error: " + ex.Message
                };
            }
            finally
            {
                if (policy != null) Marshal.ReleaseComObject(policy);
            }
        }

        private static bool SetDeviceVolume(string deviceId, int percent)
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            object volObj = null;

            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                IMMDeviceCollection collection;
                if (enumerator.EnumAudioEndpoints(EDataFlow_eRender, DEVICE_STATE_ACTIVE, out collection) != 0 || collection == null)
                {
                    return false;
                }

                try
                {
                    uint count;
                    collection.GetCount(out count);
                    for (uint i = 0; i < count; i++)
                    {
                        IMMDevice candidate;
                        if (collection.Item(i, out candidate) == 0 && candidate != null)
                        {
                            string id;
                            if (candidate.GetId(out id) == 0 && string.Equals(id, deviceId, StringComparison.OrdinalIgnoreCase))
                            {
                                dev = candidate;
                                break;
                            }
                            Marshal.ReleaseComObject(candidate);
                        }
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(collection);
                }

                if (dev == null) return false;

                if (dev.Activate(ref IID_IAudioEndpointVolume, CLSCTX_ALL, IntPtr.Zero, out volObj) != 0 || volObj == null)
                {
                    return false;
                }

                var endpointVol = (IAudioEndpointVolume)volObj;
                Guid ctx = Guid.Empty;
                endpointVol.SetMute(false, ref ctx);
                int hr = endpointVol.SetMasterVolumeLevelScalar(percent / 100.0f, ref ctx);
                return hr == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (volObj != null) Marshal.ReleaseComObject(volObj);
                if (dev != null) Marshal.ReleaseComObject(dev);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }

        private static string GetDefaultDeviceIdInternal(IMMDeviceEnumerator enumerator)
        {
            IMMDevice defDev = null;
            try
            {
                if (enumerator.GetDefaultAudioEndpoint(EDataFlow_eRender, 0, out defDev) == 0 && defDev != null)
                {
                    string id;
                    if (defDev.GetId(out id) == 0)
                    {
                        return id;
                    }
                }
            }
            catch
            {
                // Ignore if no default device exists
            }
            finally
            {
                if (defDev != null) Marshal.ReleaseComObject(defDev);
            }
            return null;
        }

        private static string GetFriendlyName(IMMDevice dev)
        {
            IPropertyStore props = null;
            try
            {
                if (dev.OpenPropertyStore(STGM_READ, out props) != 0 || props == null)
                {
                    return "";
                }

                var key = new PROPERTYKEY
                {
                    fmtid = PKEY_Device_FriendlyName_FmtId,
                    pid = PKEY_Device_FriendlyName_Pid
                };
                PROPVARIANT pv;
                if (props.GetValue(ref key, out pv) == 0)
                {
                    try
                    {
                        if (pv.vt == VT_LPWSTR && pv.p != IntPtr.Zero)
                        {
                            return Marshal.PtrToStringUni(pv.p) ?? "";
                        }
                    }
                    finally
                    {
                        PropVariantClear(ref pv);
                    }
                }
            }
            catch
            {
                // Ignore property read errors
            }
            finally
            {
                if (props != null) Marshal.ReleaseComObject(props);
            }
            return "";
        }
    }
}
