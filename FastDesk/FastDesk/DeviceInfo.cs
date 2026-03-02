using Microsoft.Win32;

namespace FastDesk
{
    public static class DeviceInfo
    {
        public static string GetDeviceId()
        {
            const string keyPath = @"SOFTWARE\Microsoft\Cryptography";
            const string valueName = "MachineGuid";

            // 64-bit
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var key = baseKey.OpenSubKey(keyPath))
                {
                    var v = key != null ? key.GetValue(valueName) as string : null;
                    if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
                }
            }
            catch { }

            // 32-bit fallback
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
                using (var key = baseKey.OpenSubKey(keyPath))
                {
                    var v = key != null ? key.GetValue(valueName) as string : null;
                    if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
                }
            }
            catch { }

            return "UNKNOWN_DEVICE";
        }
    }
}
