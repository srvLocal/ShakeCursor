using System;
using System.Reflection;

namespace ShakeCursor
{
    public static class AppVersion
    {
        private static readonly Version CachedVersion = ReadAssemblyVersion();

        private static Version ReadAssemblyVersion()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                if (asm != null)
                {
                    Version v = asm.GetName().Version;
                    if (v != null)
                    {
                        return v;
                    }
                }
            }
            catch
            {
                // Fallback below
            }

            return new Version(1, 8, 1, 0);
        }

        public static string Full
        {
            get { return FormatFull(CachedVersion); }
        }

        public static string Display
        {
            get { return FormatDisplay(CachedVersion); }
        }

        public static string Badge
        {
            get { return FormatBadge(CachedVersion); }
        }

        public static string FormatFull(Version v)
        {
            if (v == null)
            {
                return "1.8.1.0";
            }

            int build = v.Build >= 0 ? v.Build : 0;
            int rev = v.Revision >= 0 ? v.Revision : 0;
            return v.Major.ToString() + "." + v.Minor.ToString() + "." + build.ToString() + "." + rev.ToString();
        }

        public static string FormatDisplay(Version v)
        {
            if (v == null)
            {
                return "1.8.1";
            }

            int build = v.Build >= 0 ? v.Build : 0;
            return v.Major.ToString() + "." + v.Minor.ToString() + "." + build.ToString();
        }

        public static string FormatBadge(Version v)
        {
            if (v == null)
            {
                return "v1.8.1";
            }

            int build = v.Build >= 0 ? v.Build : 0;
            if (build == 0)
            {
                return "v" + v.Major.ToString() + "." + v.Minor.ToString();
            }

            return "v" + v.Major.ToString() + "." + v.Minor.ToString() + "." + build.ToString();
        }
    }
}
