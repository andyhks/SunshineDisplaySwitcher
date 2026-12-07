using System;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;
using System.Text;

namespace SunshineDisplaySwitcher
{
    public class SunshineStatusInfo
    {
        public bool ServiceOrProcessRunning { get; set; }
        public string ServiceStatusText { get; set; }
        public bool LogFileExists { get; set; }
        public bool IsSessionActive { get; set; }
    }

    public class SunshineLogMonitor
    {
        private string _logPath;
        private long _lastOffset;
        private string _partialLine = "";
        private bool _initialized;

        public event EventHandler<string> ClientConnected;
        public event EventHandler<string> ClientDisconnected;
        public event EventHandler LogResetDetected;
        public event EventHandler<string> MonitorError;

        public string LogPath
        {
            get { return _logPath; }
            set
            {
                if (!string.Equals(_logPath, value, StringComparison.OrdinalIgnoreCase))
                {
                    _logPath = value;
                    ResetPosition();
                }
            }
        }

        public bool IsSessionActive { get; private set; }

        public SunshineLogMonitor(string logPath)
        {
            _logPath = logPath;
        }

        public void ResetPosition()
        {
            _initialized = false;
            _lastOffset = 0;
            _partialLine = "";
            IsSessionActive = false;
        }

        public void Poll()
        {
            if (string.IsNullOrEmpty(_logPath) || !File.Exists(_logPath))
            {
                _initialized = false;
                _lastOffset = 0;
                _partialLine = "";
                return;
            }

            try
            {
                using (var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long len = fs.Length;

                    if (!_initialized)
                    {
                        InitializeFromTail(fs, len);
                        _lastOffset = len;
                        _initialized = true;
                        return;
                    }

                    // Log rotated or Sunshine restarted and truncated sunshine.log
                    if (len < _lastOffset)
                    {
                        _lastOffset = 0;
                        _partialLine = "";
                        bool wasActive = IsSessionActive;
                        IsSessionActive = false;
                        if (wasActive && LogResetDetected != null)
                        {
                            LogResetDetected(this, EventArgs.Empty);
                        }
                    }

                    if (len == _lastOffset)
                    {
                        return;
                    }

                    fs.Seek(_lastOffset, SeekOrigin.Begin);
                    int toRead = (int)Math.Min(len - _lastOffset, 1024 * 1024);
                    byte[] buffer = new byte[toRead];
                    int bytesRead = fs.Read(buffer, 0, toRead);
                    if (bytesRead <= 0)
                    {
                        return;
                    }

                    _lastOffset += bytesRead;
                    string chunk = _partialLine + Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    ProcessChunk(chunk, true);
                }
            }
            catch (Exception ex)
            {
                if (MonitorError != null)
                {
                    MonitorError(this, ex.Message);
                }
            }
        }

        private void InitializeFromTail(FileStream fs, long len)
        {
            // Inspect last 64 KB to see whether a session is already active when app opens
            long start = Math.Max(0, len - 65536);
            fs.Seek(start, SeekOrigin.Begin);
            int size = (int)(len - start);
            byte[] buffer = new byte[size];
            int read = fs.Read(buffer, 0, size);
            if (read <= 0) return;

            string tail = Encoding.UTF8.GetString(buffer, 0, read);
            string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool active = false;
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (IsSessionStartMarker(line))
                {
                    active = true;
                }
                else if (IsSessionEndMarker(line))
                {
                    active = false;
                }
                else if (IsSunshineStartupLine(line))
                {
                    active = false;
                }
            }
            IsSessionActive = active;
        }

        private void ProcessChunk(string chunk, bool raiseEvents)
        {
            int lineStart = 0;
            for (int i = 0; i < chunk.Length; i++)
            {
                if (chunk[i] == '\n')
                {
                    string line = chunk.Substring(lineStart, i - lineStart).TrimEnd('\r').Trim();
                    lineStart = i + 1;
                    if (line.Length > 0)
                    {
                        HandleLine(line, raiseEvents);
                    }
                }
            }

            if (lineStart < chunk.Length)
            {
                _partialLine = chunk.Substring(lineStart);
            }
            else
            {
                _partialLine = "";
            }
        }

        private void HandleLine(string line, bool raiseEvents)
        {
            if (IsSessionStartMarker(line))
            {
                IsSessionActive = true;
                if (raiseEvents && ClientConnected != null)
                {
                    ClientConnected(this, line);
                }
            }
            else if (IsSessionEndMarker(line))
            {
                IsSessionActive = false;
                if (raiseEvents && ClientDisconnected != null)
                {
                    ClientDisconnected(this, line);
                }
            }
            else if (IsSunshineStartupLine(line))
            {
                bool wasActive = IsSessionActive;
                IsSessionActive = false;
                if (raiseEvents && wasActive && LogResetDetected != null)
                {
                    LogResetDetected(this, EventArgs.Empty);
                }
            }
        }

        private static bool IsSessionStartMarker(string line)
        {
            return line.IndexOf("CLIENT CONNECTED", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsSessionEndMarker(string line)
        {
            return line.IndexOf("CLIENT DISCONNECTED", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsSunshineStartupLine(string line)
        {
            return line.IndexOf("Sunshine version:", StringComparison.OrdinalIgnoreCase) >= 0
                || line.IndexOf("System Tray", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static SunshineStatusInfo GetSunshineStatus(string logPath, bool sessionActive)
        {
            var info = new SunshineStatusInfo
            {
                LogFileExists = !string.IsNullOrEmpty(logPath) && File.Exists(logPath),
                IsSessionActive = sessionActive,
                ServiceOrProcessRunning = false,
                ServiceStatusText = "Not Running"
            };

            try
            {
                using (var sc = new ServiceController("SunshineService"))
                {
                    if (sc.Status == ServiceControllerStatus.Running)
                    {
                        info.ServiceOrProcessRunning = true;
                        info.ServiceStatusText = "SunshineService Running";
                        return info;
                    }
                    info.ServiceStatusText = "SunshineService: " + sc.Status;
                }
            }
            catch
            {
                // Service may not exist if user runs portable/user-mode Sunshine
            }

            try
            {
                var procs = Process.GetProcessesByName("sunshine");
                if (procs != null && procs.Length > 0)
                {
                    info.ServiceOrProcessRunning = true;
                    info.ServiceStatusText = "sunshine.exe Running";
                    foreach (var p in procs) p.Dispose();
                }
            }
            catch
            {
                // Ignore process enumeration errors
            }

            return info;
        }
    }
}
