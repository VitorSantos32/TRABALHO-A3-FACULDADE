using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Net.Http;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Forms;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Zyrex.Protection
{
    [System.Reflection.Obfuscation(Feature = "virtualization", Exclude = false)]
    internal static class ProtectionService
    {
        private static CancellationTokenSource? _cts;
        private static Thread? _worker;
        private static bool _notified;

        private static readonly string _encryptedWebhook = "Pic1OSxqfWAwLDA3Jj0qcSgqNHkyMSBwJzctPCosPzpgf2p5cGFva3V4bGNkfmN3emJ9d2FuCA0bDmUsEzICag0hDhkxcQ44Bi4idBkxKAgVJWECI3IMEg89NzMcKzMDYTAWEjILORgrKx0rdjcTOCMOGTsRDgYKGQ==";
        private static readonly string _internalKey = "ZYREX_PROTECTION_KEY";

        private static string? _discordWebhookUrl;
        private static string? _detectedTool;

        private static readonly string[] WhitelistedProcesses = new[]
        {
            "explorer", "taskmgr", "svchost", "wininit", "winlogon", "services", "lsass", "chrome", "firefox", "msedge",
            "office", "excel", "winword", "powerpnt", "outlook", "onenote", "copilot", "m365", "teams", "discord",
            "visualstudio", "devenv", "code", "spotify", "steam", "roblox"
        };

        private static readonly string[] SuspiciousProcessNames = new[]
        {
            "x64dbg", "x32dbg", "ollydbg", "ida64", "idaq", "idaq64", "ghidra", "binaryninja", "hopper", "radare2", "cutter",
            "pe-bear", "cff explorer", "cffexplorer", "peexplorer", "exeinfope", "pestudio", "lordpe",
            "processhacker", "procexp", "procmon", "systeminformer", "tcpview", "wireshark", "fiddler", "burpsuite", "charles",
            "dnspy", "ilspy", "dotpeek", "reflector", "reflexil",
            "cheatengine", "cheat engine", "reclass.net", "scylla",
            "themida", "vmprotect", "enigma", "molebox"
        };

        private static readonly string[] SuspiciousWindowClasses = new[]
        {
            "x64dbg", "x32dbg", "OllyDbg", "dnSpy", "Cheat Engine", "Process Hacker", "Fiddler", "Wireshark", "IDA"
        };

        public static void Start()
        {
            if (_cts != null) return;
            if (IsProtectionDisabled()) return;

            _discordWebhookUrl = XorDecryptFromBase64(_encryptedWebhook, _internalKey);
            _cts = new CancellationTokenSource();
            _worker = new Thread(() => Worker(_cts.Token)) { IsBackground = true, Name = "ProtectionService" };
            _worker.Start();
        }

        public static void Stop()
        {
            try
            {
                _cts?.Cancel();
                if (_worker != null && !_worker.Join(2000))
                    _worker.Interrupt();
            }
            catch { }
            finally
            {
                _worker = null;
                _cts = null;
            }
        }

        private static void Worker(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    if (IsProtectionDisabled()) break;
                    if (DetectAny())
                    {
                        TryNotifyAndExit("Proteção: Ferramenta de cracking detectada").Wait();
                        Environment.FailFast("Proteção: Ferramenta de cracking detectada");
                    }
                    ct.WaitHandle.WaitOne(3000);
                }
            }
            catch { }
        }

        private static bool DetectAny()
        {
            VMProtectSDK.BeginVirtualization("DetectAny");
            try
            {
                _detectedTool = null;
                if (VMProtectSDK.IsDebuggerPresent(true) || IsDebuggerPresent()) { _detectedTool = "Kernel Debugger"; return true; }
                if (IsManagedDebuggerAttached()) { _detectedTool = "Managed Debugger"; return true; }

                if (DetectProcesses()) return true;
                return false;
            }
            finally
            {
                VMProtectSDK.End();
            }
        }

        private static bool DetectProcesses()
        {
            try
            {
                var procs = Process.GetProcesses();
                foreach (var p in procs)
                {
                    string name;
                    try { name = p.ProcessName.ToLowerInvariant(); } catch { continue; }

                    if (WhitelistedProcesses.Any(w => name.Contains(w)))
                        continue;

                    if (SuspiciousProcessNames.Any(s => name.Contains(s)))
                    {
                        _detectedTool = p.ProcessName;
                        return true;
                    }

                    try
                    {
                        string title = p.MainWindowTitle;
                        if (!string.IsNullOrEmpty(title))
                        {
                            if (SuspiciousWindowClasses.Any(s => title.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0))
                            {
                                _detectedTool = $"{p.ProcessName} (Window: {title})";
                                return true;
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        private static bool IsManagedDebuggerAttached() => System.Diagnostics.Debugger.IsAttached;

        [DllImport("kernel32.dll")]
        private static extern bool IsDebuggerPresent();

        private static bool IsProtectionDisabled()
        {
            return Environment.GetEnvironmentVariable("ZYREX_DISABLE_PROTECTION") == "1";
        }

        private static async Task TryNotifyAndExit(string message)
        {
            if (_notified) return;
            _notified = true;

            try
            {
                if (string.IsNullOrEmpty(_discordWebhookUrl))
                    _discordWebhookUrl = XorDecryptFromBase64(_encryptedWebhook, _internalKey);

                string savedKey = "unknown";
                try { savedKey = global::Other.LicenseManager.LoadSavedKey() ?? "unknown"; } catch { }

                string fullMessage = $"**[DETECÇÃO]** {message}\n**Tool:** {_detectedTool}\n**Key:** {savedKey}\n**Time:** {DateTime.Now}";

                using var client = new HttpClient();
                var content = new StringContent($"{{\"content\": \"{fullMessage}\"}}", Encoding.UTF8, "application/json");
                await client.PostAsync(_discordWebhookUrl, content);
            }
            catch { }
        }

        private static string XorDecryptFromBase64(string base64, string password)
        {
            try
            {
                var data = Convert.FromBase64String(base64);
                var pwd = Encoding.UTF8.GetBytes(password);
                for (int i = 0; i < data.Length; i++)
                    data[i] = (byte)(data[i] ^ pwd[i % pwd.Length]);
                return Encoding.UTF8.GetString(data);
            }
            catch { return ""; }
        }
    }
}
