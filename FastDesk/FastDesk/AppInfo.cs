using System.Reflection;

namespace FastDesk   // ⬅⬅⬅ SHU JUDA MUHIM
{
    public static class AppInfo
    {
        public static string Version
        {
            get
            {
                var asm = Assembly.GetExecutingAssembly();

                var info = asm
                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                    ?.InformationalVersion;

                if (!string.IsNullOrWhiteSpace(info))
                    return info;

                return asm.GetName().Version?.ToString() ?? "0.0.0";
            }
        }

        public static string FooterText =>
            $"⚡ FastDesk {Version} • Litsenziya va update keyingi versiyada";
    }
}
