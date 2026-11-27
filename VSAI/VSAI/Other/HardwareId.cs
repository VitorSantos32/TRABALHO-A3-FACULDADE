using Microsoft.Win32;

namespace Other
{

    internal static class HardwareId
    {
        private static string? _cached;

        public static string Get()
        {
            if (_cached != null)
                return _cached;

            _cached = ReadMachineGuid();
            return _cached;
        }

        private static string ReadMachineGuid()
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
                string guid = key?.GetValue("MachineGuid")?.ToString() ?? string.Empty;
                return guid.Trim().ToLowerInvariant();
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
