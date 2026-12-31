using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ShakeCursor
{
    public sealed class DiscoveredGame
    {
        public string DisplayName { get; set; }
        public string ExeName { get; set; }
        public string Folder { get; set; }

        public override string ToString()
        {
            return DisplayName + " — " + ExeName;
        }
    }

    public static class GameDetector
    {
        private static readonly HashSet<string> IgnoredExactExes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "steam.exe",
            "steamwebhelper.exe",
            "steamerrorreporter.exe",
            "steamerrorreporter64.exe",
            "gameoverlayui.exe",
            "wallpaper32.exe",
            "wallpaper64.exe",
            "ui32.exe",
            "losslessscaling.exe",
            "soundpad.exe",
            "blender.exe",
            "aseprite.exe",
            "obs64.exe",
            "obs32.exe",
            "sharex.exe",
            "epicgameslauncher.exe",
            "epicwebhelper.exe",
            "riotclientservices.exe",
            "riotclientux.exe",
            "riotclientcrashhandler.exe",
            "battle.net.exe",
            "agent.exe",
            "upc.exe",
            "ubisoftconnect.exe",
            "eadesktop.exe",
            "eabackgroundservice.exe",
            "galaxyclient.exe",
            "playnite.desktopapp.exe",
            "playnite.fullscreenapp.exe",
            "discord.exe",
            "chrome.exe",
            "msedge.exe",
            "firefox.exe",
            "opera.exe",
            "brave.exe",
            "vlc.exe",
            "mpv.exe",
            "explorer.exe",
            "vgc.exe",
            "vgtray.exe",
            "dxsetup.exe",
            "vcredist_x64.exe",
            "vcredist_x86.exe",
            "vc_redist.x64.exe",
            "vc_redist.x86.exe",
            "dotnetfx35.exe",
            "unitycrashhandler64.exe",
            "unitycrashhandler32.exe",
            "unrealcefsubprocess.exe",
            "ue4prereqsetup_x64.exe",
            "ueprereqsetup_x64.exe",
            "easyanticheat_eos_setup.exe",
            "start_protected_game.exe",
            "7z.exe",
            "7za.exe",
            "patcher.exe"
        };

        private static readonly string[] IgnoredSubstrings = new string[]
        {
            "unins",
            "setup",
            "redist",
            "crashreport",
            "crashhandler",
            "updater",
            "launcher",
            "anticheat",
            "beservice",
            "eac_",
            "prereq",
            "vc_redist",
            "vcredist",
            "installscript",
            "configurator",
            "benchmark"
        };

        private static readonly string[] GameDirectoryMarkers = new string[]
        {
            @"\steamapps\common\",
            @"\epic games\",
            @"\riot games\",
            @"\battle.net\",
            @"\gog games\",
            @"\gog galaxy\games\",
            @"\ea games\",
            @"\origin games\",
            @"\ubisoft game launcher\games\",
            @"\xboxgames\",
            @"\hoyoplay\games\",
            @"\wargaming.net\",
            @"\lesta\",
            @"\games\"
        };

        private static readonly HashSet<string> KnownProtectedGames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "valorant.exe",
            "valorant-win64-shipping.exe",
            "fortniteclient-win64-shipping.exe",
            "cs2.exe",
            "dota2.exe",
            "league of legends.exe",
            "r5apex.exe",
            "r5apex_dx12.exe",
            "tslgame.exe",
            "rainbowsix.exe",
            "rainbowsix_vulkan.exe",
            "destiny2.exe",
            "overwatch.exe",
            "escapefromtarkov.exe",
            "rustclient.exe",
            "helldivers2.exe",
            "deadlock.exe",
            "marvel-win64-shipping.exe",
            "genshinimpact.exe",
            "starrail.exe",
            "zenlesszonezero.exe",
            "worldoftanks.exe",
            "aces.exe",
            "cod.exe",
            "bf2042.exe",
            "eldenring.exe",
            "cyberpunk2077.exe",
            "gta5.exe",
            "gta5_enhanced.exe",
            "rdr2.exe"
        };

        private static readonly object CacheLock = new object();
        private static List<string> _cachedSteamRoots;
        private static DateTime _cacheExpiresUtc = DateTime.MinValue;

        public static List<string> ParseSteamLibraryPaths(string vdfContent)
        {
            List<string> results = new List<string>();
            if (string.IsNullOrEmpty(vdfContent))
            {
                return results;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Regex regex = new Regex("\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
            MatchCollection matches = regex.Matches(vdfContent);

            for (int i = 0; i < matches.Count; i++)
            {
                string raw = matches[i].Groups[1].Value;
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                string path = raw.Replace("\\\\", "\\").Replace('/', '\\').TrimEnd('\\');
                if (path.Length > 0 && seen.Add(path))
                {
                    results.Add(path);
                }
            }

            return results;
        }

        public static bool IsIgnoredUtilityExecutable(string exeName)
        {
            string normalized = AppSettings.NormalizeProcessName(exeName);
            if (normalized.Length == 0)
            {
                return true;
            }

            if (IgnoredExactExes.Contains(normalized))
            {
                return true;
            }

            for (int i = 0; i < IgnoredSubstrings.Length; i++)
            {
                if (normalized.IndexOf(IgnoredSubstrings[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsKnownProtectedGameExecutable(string exeName)
        {
            string normalized = AppSettings.NormalizeProcessName(exeName);
            if (normalized.Length == 0 || IsIgnoredUtilityExecutable(normalized))
            {
                return false;
            }

            return KnownProtectedGames.Contains(normalized);
        }

        public static bool IsGameExecutablePath(string fullPath, IList<string> extraLibraryRoots)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
            {
                return false;
            }

            string normalizedPath = fullPath.Trim().Trim('"').Replace('/', '\\');
            string exeName = AppSettings.NormalizeProcessName(normalizedPath);
            if (exeName.Length == 0 || IsIgnoredUtilityExecutable(exeName))
            {
                return false;
            }

            string lowerPath = normalizedPath.ToLowerInvariant();

            if (extraLibraryRoots != null)
            {
                for (int i = 0; i < extraLibraryRoots.Count; i++)
                {
                    string root = extraLibraryRoots[i];
                    if (string.IsNullOrWhiteSpace(root))
                    {
                        continue;
                    }

                    string normalizedRoot = root.Trim().Replace('/', '\\').TrimEnd('\\').ToLowerInvariant() + "\\";
                    if (lowerPath.StartsWith(normalizedRoot, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            for (int i = 0; i < GameDirectoryMarkers.Length; i++)
            {
                if (lowerPath.IndexOf(GameDirectoryMarkers[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static List<string> GetSteamLibraryRootsCached()
        {
            lock (CacheLock)
            {
                if (_cachedSteamRoots != null && DateTime.UtcNow < _cacheExpiresUtc)
                {
                    return _cachedSteamRoots;
                }

                _cachedSteamRoots = GetSteamLibraryRoots(true);
                _cacheExpiresUtc = DateTime.UtcNow.AddMinutes(5);
                return _cachedSteamRoots;
            }
        }

        public static List<string> GetSteamLibraryRoots(bool refresh)
        {
            List<string> commonRoots = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            List<string> steamInstalls = new List<string>();
            TryAddRegistryPath(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath", steamInstalls);
            TryAddRegistryPath(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", steamInstalls);
            TryAddRegistryPath(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath", steamInstalls);

            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrEmpty(pf86))
            {
                steamInstalls.Add(Path.Combine(pf86, "Steam"));
            }

            for (int i = 0; i < steamInstalls.Count; i++)
            {
                string installDir = steamInstalls[i].Replace('/', '\\').TrimEnd('\\');
                AddCommonRoot(Path.Combine(installDir, "steamapps", "common"), seen, commonRoots);

                string vdfPath = Path.Combine(installDir, "steamapps", "libraryfolders.vdf");
                try
                {
                    if (File.Exists(vdfPath))
                    {
                        string vdf = File.ReadAllText(vdfPath);
                        List<string> libs = ParseSteamLibraryPaths(vdf);
                        for (int j = 0; j < libs.Count; j++)
                        {
                            AddCommonRoot(Path.Combine(libs[j], "steamapps", "common"), seen, commonRoots);
                        }
                    }
                }
                catch
                {
                    // Ignore unreadable VDF files
                }
            }

            if (refresh)
            {
                lock (CacheLock)
                {
                    _cachedSteamRoots = commonRoots;
                    _cacheExpiresUtc = DateTime.UtcNow.AddMinutes(5);
                }
            }

            return commonRoots;
        }

        private static void TryAddRegistryPath(RegistryKey hive, string subKey, string valueName, List<string> target)
        {
            try
            {
                using (RegistryKey key = hive.OpenSubKey(subKey, false))
                {
                    if (key == null)
                    {
                        return;
                    }

                    object raw = key.GetValue(valueName);
                    if (raw != null)
                    {
                        string str = raw.ToString().Trim();
                        if (str.Length > 0)
                        {
                            target.Add(str);
                        }
                    }
                }
            }
            catch
            {
                // Ignore registry read failures
            }
        }

        private static void AddCommonRoot(string path, HashSet<string> seen, List<string> target)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            string normalized = path.Replace('/', '\\').TrimEnd('\\');
            if (seen.Add(normalized))
            {
                target.Add(normalized);
            }
        }

        public static List<DiscoveredGame> ScanInstalledGames()
        {
            List<string> scanRoots = new List<string>();
            HashSet<string> seenRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            List<string> steamRoots = GetSteamLibraryRoots(true);
            for (int i = 0; i < steamRoots.Count; i++)
            {
                AddExistingRoot(steamRoots[i], seenRoots, scanRoots);
            }

            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                string[] relativeRoots = new string[]
                {
                    "Games",
                    "Epic Games",
                    "Riot Games",
                    "GOG Games",
                    "XboxGames",
                    @"Program Files\Epic Games",
                    @"Program Files (x86)\Epic Games",
                    @"Program Files (x86)\GOG Galaxy\Games",
                    @"Program Files\EA Games",
                    @"Program Files (x86)\Origin Games",
                    @"Program Files (x86)\Ubisoft\Ubisoft Game Launcher\games",
                    @"Program Files (x86)\Steam\steamapps\common"
                };

                for (int d = 0; d < drives.Length; d++)
                {
                    DriveInfo drive = drives[d];
                    if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                    {
                        continue;
                    }

                    string root = drive.RootDirectory.FullName;
                    for (int r = 0; r < relativeRoots.Length; r++)
                    {
                        AddExistingRoot(Path.Combine(root, relativeRoots[r]), seenRoots, scanRoots);
                    }
                }
            }
            catch
            {
                // Ignore drive enumeration failures
            }

            List<DiscoveredGame> discovered = new List<DiscoveredGame>();
            HashSet<string> seenExes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int maxFoldersScanned = 400;
            int scannedFolders = 0;

            for (int r = 0; r < scanRoots.Count; r++)
            {
                string root = scanRoots[r];
                string[] gameDirs;
                try
                {
                    gameDirs = Directory.GetDirectories(root);
                }
                catch
                {
                    continue;
                }

                for (int g = 0; g < gameDirs.Length; g++)
                {
                    if (scannedFolders >= maxFoldersScanned)
                    {
                        break;
                    }

                    string gameDir = gameDirs[g];
                    string folderName = Path.GetFileName(gameDir);
                    if (string.IsNullOrWhiteSpace(folderName))
                    {
                        continue;
                    }

                    string lowerFolder = folderName.ToLowerInvariant();
                    if (lowerFolder.Contains("steamworks") ||
                        lowerFolder.Contains("redistributable") ||
                        lowerFolder == "wallpaper_engine" ||
                        lowerFolder == "steam controller configs" ||
                        lowerFolder == "common")
                    {
                        continue;
                    }

                    scannedFolders++;
                    string bestExePath = FindPrimaryExecutable(gameDir);
                    if (string.IsNullOrEmpty(bestExePath))
                    {
                        continue;
                    }

                    string exeName = AppSettings.NormalizeProcessName(bestExePath);
                    if (exeName.Length == 0 || !seenExes.Add(exeName))
                    {
                        continue;
                    }

                    DiscoveredGame entry = new DiscoveredGame();
                    entry.DisplayName = folderName;
                    entry.ExeName = exeName;
                    entry.Folder = gameDir;
                    discovered.Add(entry);
                }
            }

            discovered.Sort(delegate(DiscoveredGame a, DiscoveredGame b)
            {
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });

            return discovered;
        }

        private static void AddExistingRoot(string path, HashSet<string> seen, List<string> target)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            string normalized = path.Replace('/', '\\').TrimEnd('\\');
            try
            {
                if (seen.Add(normalized) && Directory.Exists(normalized))
                {
                    target.Add(normalized);
                }
            }
            catch
            {
                // Ignore inaccessible paths
            }
        }

        private static string FindPrimaryExecutable(string gameDir)
        {
            string bestPath = null;
            long bestScore = -1;
            string folderHint = (Path.GetFileName(gameDir) ?? string.Empty).Replace(" ", string.Empty).ToLowerInvariant();

            CollectCandidates(gameDir, 0, 2, folderHint, ref bestPath, ref bestScore);
            return bestPath;
        }

        private static void CollectCandidates(string dir, int depth, int maxDepth, string folderHint, ref string bestPath, ref long bestScore)
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(dir, "*.exe");
            }
            catch
            {
                return;
            }

            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                string name = Path.GetFileName(file);
                if (IsIgnoredUtilityExecutable(name))
                {
                    continue;
                }

                long len = 0;
                try
                {
                    FileInfo info = new FileInfo(file);
                    len = info.Length;
                }
                catch
                {
                    continue;
                }

                // Prefer real game executables (>100KB) and give bonus to root / matching folder name
                if (len < 100 * 1024)
                {
                    continue;
                }

                long score = len;
                string stem = Path.GetFileNameWithoutExtension(file).Replace(" ", string.Empty).ToLowerInvariant();
                if (depth == 0)
                {
                    score += 50L * 1024 * 1024;
                }
                if (folderHint.Length >= 3 && (stem.Contains(folderHint) || folderHint.Contains(stem)))
                {
                    score += 100L * 1024 * 1024;
                }
                if (stem.EndsWith("-win64-shipping", StringComparison.Ordinal))
                {
                    score += 150L * 1024 * 1024;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPath = file;
                }
            }

            if (depth >= maxDepth)
            {
                return;
            }

            string[] subDirs;
            try
            {
                subDirs = Directory.GetDirectories(dir);
            }
            catch
            {
                return;
            }

            // Cap subdirectories walked per game folder to keep scan snappy
            int limit = Math.Min(subDirs.Length, 16);
            for (int i = 0; i < limit; i++)
            {
                string subName = (Path.GetFileName(subDirs[i]) ?? string.Empty).ToLowerInvariant();
                if (subName == "_commonredist" ||
                    subName == "redist" ||
                    subName == "directx" ||
                    subName == "crashreporter" ||
                    subName == "easyanticheat" ||
                    subName == "battleye" ||
                    subName == "logs" ||
                    subName == "content")
                {
                    continue;
                }

                CollectCandidates(subDirs[i], depth + 1, maxDepth, folderHint, ref bestPath, ref bestScore);
            }
        }
    }
}
