using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using ShakeCursor;

namespace ShakeCursor.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("Running ShakeCursor unit tests...");

            Run("Test_GenuineHorizontalShake_Triggers", Test_GenuineHorizontalShake_Triggers);
            Run("Test_GenuineDiagonalShake_Triggers", Test_GenuineDiagonalShake_Triggers);
            Run("Test_NegativeMonitorCoordinates_Triggers", Test_NegativeMonitorCoordinates_Triggers);
            Run("Test_FastStraightLineAcrossMonitors_DoesNotTrigger", Test_FastStraightLineAcrossMonitors_DoesNotTrigger);
            Run("Test_SmallMicroJitter_DoesNotTrigger", Test_SmallMicroJitter_DoesNotTrigger);
            Run("Test_SensitivityScaling_LowRequiresMoreMovementThanHigh", Test_SensitivityScaling_LowRequiresMoreMovementThanHigh);
            Run("Test_IdleGapReset_DoesNotCreateFakeSegment", Test_IdleGapReset_DoesNotCreateFakeSegment);
            Run("Test_Animation_GrowHoldShrinkLifecycle", Test_Animation_GrowHoldShrinkLifecycle);
            Run("Test_Animation_ReshakeMidShrink_ReversesSmoothlyWithoutSnap", Test_Animation_ReshakeMidShrink_ReversesSmoothlyWithoutSnap);
            Run("Test_Animation_DismissFastOnClick_CompletesIn100Ms", Test_Animation_DismissFastOnClick_CompletesIn100Ms);
            Run("Test_Settings_SaveLoadRoundTrip_AndClamping", Test_Settings_SaveLoadRoundTrip_AndClamping);
            Run("Test_Settings_CorruptFile_FallsBackToDefaults", Test_Settings_CorruptFile_FallsBackToDefaults);
            Run("Test_Settings_ProcessNameNormalization", Test_Settings_ProcessNameNormalization);
            Run("Test_GameGuard_FullscreenRect_DistinguishesMaximizedFromBorderless", Test_GameGuard_FullscreenRect_DistinguishesMaximizedFromBorderless);
            Run("Test_GameGuard_ProcessExclusion_CaseInsensitive", Test_GameGuard_ProcessExclusion_CaseInsensitive);
            Run("Test_GameDetector_ParseSteamLibraryVdf_MultipleDrives", Test_GameDetector_ParseSteamLibraryVdf_MultipleDrives);
            Run("Test_GameDetector_IsGameExecutablePath_DetectsGamesAndRejectsUtilities", Test_GameDetector_IsGameExecutablePath_DetectsGamesAndRejectsUtilities);
            Run("Test_Settings_AutoExclusion_RespectsWhitelistOnRemoveAndManualReAdd", Test_Settings_AutoExclusion_RespectsWhitelistOnRemoveAndManualReAdd);
            Run("Test_Settings_LegacyJsonMissingNewFields_DefaultsAutoDetectTrue", Test_Settings_LegacyJsonMissingNewFields_DefaultsAutoDetectTrue);
            Run("Test_Settings_CursorStyle_AutoDefaultAndMigration", Test_Settings_CursorStyle_AutoDefaultAndMigration);
            Run("Test_CustomCursorCapture_ClassifyCursorMode_AllCases", Test_CustomCursorCapture_ClassifyCursorMode_AllCases);
            Run("Test_Settings_PortableModeResolution", Test_Settings_PortableModeResolution);
            Run("Test_Settings_AutoAddedProcessesTracking", Test_Settings_AutoAddedProcessesTracking);
            Run("Test_GameDetector_KnownProtectedGames", Test_GameDetector_KnownProtectedGames);
            Run("Test_CustomCursorCapture_IsPixelArtBitmap", Test_CustomCursorCapture_IsPixelArtBitmap);
            Run("Test_AppLogger_WritesAndRotates", Test_AppLogger_WritesAndRotates);
            Run("Test_ShakeDetector_DynamicIntensityScaling", Test_ShakeDetector_DynamicIntensityScaling);
            Run("Test_Animation_BoostTarget_RampsUpWithoutShrinking", Test_Animation_BoostTarget_RampsUpWithoutShrinking);
            Run("Test_DoubleTapDetector_CleanAndRejections", Test_DoubleTapDetector_CleanAndRejections);
            Run("Test_MonitorNavigator_WrapAndNegativeCoords", Test_MonitorNavigator_WrapAndNegativeCoords);
            Run("Test_Localizer_ResolveAndKeyParity", Test_Localizer_ResolveAndKeyParity);
            Run("Test_Settings_V12LegacyJson_DefaultsNewV13Fields", Test_Settings_V12LegacyJson_DefaultsNewV13Fields);

            Console.WriteLine();
            Console.WriteLine(string.Format("Results: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("  [PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("  [FAIL] " + name + ": " + ex.Message);
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void AssertFalse(bool condition, string message)
        {
            if (condition)
            {
                throw new Exception(message);
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(string.Format("{0} (expected: {1}, actual: {2})", message, expected, actual));
            }
        }

        private static bool FeedShake(ShakeDetector detector, double startX, double startY, double ampX, double ampY, int halfCycles, int stepMs, double dpiScale, int sensitivity)
        {
            long t = 1000;
            bool triggered = false;
            detector.Feed(startX, startY, dpiScale, t, sensitivity, false);
            for (int c = 1; c <= halfCycles; c++)
            {
                double targetX = (c % 2 == 1) ? (startX + ampX) : startX;
                double targetY = (c % 2 == 1) ? (startY + ampY) : startY;
                int subSteps = 4;
                double prevX = (c % 2 == 1) ? startX : (startX + ampX);
                double prevY = (c % 2 == 1) ? startY : (startY + ampY);
                for (int s = 1; s <= subSteps; s++)
                {
                    t += stepMs;
                    double frac = s / (double)subSteps;
                    double x = prevX + (targetX - prevX) * frac;
                    double y = prevY + (targetY - prevY) * frac;
                    ShakeResult res = detector.Feed(x, y, dpiScale, t, sensitivity, false);
                    if (res.Triggered)
                    {
                        triggered = true;
                    }
                }
            }

            return triggered;
        }

        private static void Test_GenuineHorizontalShake_Triggers()
        {
            ShakeDetector detector = new ShakeDetector();
            bool triggered = FeedShake(detector, 960, 540, 140, 0, 5, 10, 1.0, 5);
            AssertTrue(triggered, "Horizontal back-and-forth shake should trigger at sensitivity 5");
        }

        private static void Test_GenuineDiagonalShake_Triggers()
        {
            ShakeDetector detector = new ShakeDetector();
            bool triggered = FeedShake(detector, 500, 400, 110, 90, 5, 10, 1.0, 5);
            AssertTrue(triggered, "Diagonal back-and-forth shake should trigger at sensitivity 5");
        }

        private static void Test_NegativeMonitorCoordinates_Triggers()
        {
            ShakeDetector detector = new ShakeDetector();
            bool triggered = FeedShake(detector, -1600, -300, 140, 0, 5, 10, 1.25, 5);
            AssertTrue(triggered, "Shake on secondary monitor with negative coordinates should trigger");
        }

        private static void Test_FastStraightLineAcrossMonitors_DoesNotTrigger()
        {
            ShakeDetector detector = new ShakeDetector();
            long t = 1000;
            bool triggered = false;
            for (int x = 0; x <= 3840; x += 60)
            {
                ShakeResult res = detector.Feed(x, 540 + (x % 3 == 0 ? 5 : -5), 1.0, t, 10, false);
                if (res.Triggered)
                {
                    triggered = true;
                }
                t += 8;
            }
            AssertFalse(triggered, "Fast straight-line sweep across monitors must not trigger even at sensitivity 10");
        }

        private static void Test_SmallMicroJitter_DoesNotTrigger()
        {
            ShakeDetector detector = new ShakeDetector();
            long t = 1000;
            bool triggered = false;
            for (int i = 0; i < 40; i++)
            {
                double x = 800 + (i % 2 == 0 ? -3.0 : 3.0);
                double y = 500 + (i % 3 == 0 ? -2.0 : 2.0);
                ShakeResult res = detector.Feed(x, y, 1.0, t, 10, false);
                if (res.Triggered)
                {
                    triggered = true;
                }
                t += 8;
            }
            AssertFalse(triggered, "Small +-3px hand tremor must not trigger");
        }

        private static void Test_SensitivityScaling_LowRequiresMoreMovementThanHigh()
        {
            double lowThreshold = ShakeDetector.GetMinPathThreshold(1);
            double midThreshold = ShakeDetector.GetMinPathThreshold(5);
            double highThreshold = ShakeDetector.GetMinPathThreshold(10);
            AssertTrue(lowThreshold > midThreshold && midThreshold > highThreshold, "Lower sensitivity must require larger path length");

            ShakeDetector dLow = new ShakeDetector();
            ShakeDetector dHigh = new ShakeDetector();
            // 5 half-cycles of 80px => ~400px path (< 850 for sens 1, > 220 for sens 10)
            bool lowTrig = FeedShake(dLow, 960, 540, 80, 0, 5, 10, 1.0, 1);
            bool highTrig = FeedShake(dHigh, 960, 540, 80, 0, 5, 10, 1.0, 10);
            AssertFalse(lowTrig, "Moderate shake must not trigger at sensitivity 1");
            AssertTrue(highTrig, "Moderate shake must trigger at sensitivity 10");
        }

        private static void Test_IdleGapReset_DoesNotCreateFakeSegment()
        {
            ShakeDetector detector = new ShakeDetector();
            detector.Feed(100, 100, 1.0, 1000, 10, false);
            ShakeResult res1 = detector.Feed(1500, 100, 1.0, 2000, 10, false);
            AssertFalse(res1.Triggered, "Jump after idle gap must reset anchor");
            ShakeResult res2 = detector.Feed(100, 100, 1.0, 2010, 10, false);
            AssertFalse(res2.Triggered, "Single segment after reset must not trigger");
        }

        private static void Test_Animation_GrowHoldShrinkLifecycle()
        {
            AnimationStateMachine anim = new AnimationStateMachine();
            AssertEqual(AnimationPhase.Idle, anim.Phase, "Initial phase should be Idle");

            anim.Trigger(0, 4.0);
            AssertEqual(AnimationPhase.Growing, anim.Phase, "Phase after Trigger should be Growing");

            double midGrow = anim.Update(60);
            AssertTrue(midGrow > 1.0 && midGrow < 4.0, "Mid-grow scale should interpolate smoothly");

            double doneGrow = anim.Update(120);
            AssertEqual(4.0, doneGrow, "Scale at end of grow should match target");
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Phase at end of grow should be Holding");

            // Sustain extends hold
            anim.Sustain(400);
            anim.Update(800);
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Sustain should keep animation holding");

            // Hold expires after 450ms from last activity (400 + 450 = 850)
            anim.Update(860);
            AssertEqual(AnimationPhase.Shrinking, anim.Phase, "Phase should transition to Shrinking after hold expires");

            double midShrink = anim.Update(970);
            AssertTrue(midShrink > 1.0 && midShrink < 4.0, "Mid-shrink scale should interpolate smoothly");

            double done = anim.Update(1090);
            AssertEqual(1.0, done, "Scale should return to 1.0");
            AssertEqual(AnimationPhase.Idle, anim.Phase, "Phase should return to Idle");
        }

        private static void Test_Animation_ReshakeMidShrink_ReversesSmoothlyWithoutSnap()
        {
            AnimationStateMachine anim = new AnimationStateMachine();
            anim.Trigger(0, 4.0);
            anim.Update(120);
            anim.Update(600); // enters Shrinking
            AssertEqual(AnimationPhase.Shrinking, anim.Phase, "Should be shrinking");

            double scaleBeforeReshake = anim.Update(710);
            AssertTrue(scaleBeforeReshake > 1.2 && scaleBeforeReshake < 3.8, "Should be mid-shrink");

            anim.Trigger(710, 4.0);
            AssertEqual(AnimationPhase.Growing, anim.Phase, "Re-shake should return to Growing");
            AssertTrue(Math.Abs(anim.CurrentScale - scaleBeforeReshake) < 0.001, "Re-shake must NOT snap back to 1.0");

            double nextScale = anim.Update(730);
            AssertTrue(nextScale >= scaleBeforeReshake, "Scale must grow smoothly upward from current scale");
        }

        private static void Test_Animation_DismissFastOnClick_CompletesIn100Ms()
        {
            AnimationStateMachine anim = new AnimationStateMachine();
            anim.Trigger(0, 4.0);
            anim.Update(120);
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Should be holding");

            anim.DismissFast(200);
            AssertEqual(AnimationPhase.Shrinking, anim.Phase, "Fast dismiss should enter Shrinking");

            double halfway = anim.Update(250);
            AssertTrue(halfway > 1.0 && halfway < 4.0, "Should be halfway through fast shrink");

            double finished = anim.Update(300);
            AssertEqual(1.0, finished, "Fast shrink should finish in 100ms");
            AssertEqual(AnimationPhase.Idle, anim.Phase, "Phase should be Idle after fast shrink");
        }

        private static void Test_Settings_SaveLoadRoundTrip_AndClamping()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_test_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                AppSettings s = new AppSettings();
                s.Enabled = false;
                s.AutoStart = true;
                s.PauseInFullscreen = false;
                s.Sensitivity = 99;
                s.MaxScale = 12.5;
                s.CursorStyle = "MacOS";
                s.ExcludedProcesses.Add(@"C:\Games\CS2\cs2.exe");
                s.ExcludedProcesses.Add("Dota2");
                s.ExcludedProcesses.Add("dota2.exe");

                AppSettings.Save(s, tempFile);
                AppSettings loaded = AppSettings.Load(tempFile);

                AssertFalse(loaded.Enabled, "Enabled round-trip");
                AssertTrue(loaded.AutoStart, "AutoStart round-trip");
                AssertFalse(loaded.PauseInFullscreen, "PauseInFullscreen round-trip");
                AssertEqual(10, loaded.Sensitivity, "Sensitivity should clamp to 10");
                AssertEqual(7.0, loaded.MaxScale, "MaxScale should clamp to 7.0");
                AssertEqual("Auto", loaded.CursorStyle, "CursorStyle normalizes to unified Auto mode");
                AssertEqual(2, loaded.ExcludedProcesses.Count, "Duplicate process names should be deduplicated");
                AssertEqual("cs2.exe", loaded.ExcludedProcesses[0], "Process name normalized and sorted");
                AssertEqual("dota2.exe", loaded.ExcludedProcesses[1], "Process extension appended");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void Test_Settings_CorruptFile_FallsBackToDefaults()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_corrupt_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(tempFile, "{ not valid json !!!", Encoding.UTF8);
                AppSettings loaded = AppSettings.Load(tempFile);
                AssertTrue(loaded.Enabled, "Default Enabled should be true");
                AssertEqual(5, loaded.Sensitivity, "Default Sensitivity should be 5");
                AssertEqual(4.0, loaded.MaxScale, "Default MaxScale should be 4.0");
                AssertEqual("Auto", loaded.CursorStyle, "Default CursorStyle should be Auto");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void Test_Settings_ProcessNameNormalization()
        {
            AssertEqual("valorant.exe", AppSettings.NormalizeProcessName("  VALORANT  "), "Uppercase bare name");
            AssertEqual("game.exe", AppSettings.NormalizeProcessName("\"C:\\Program Files\\Game\\Game.EXE\""), "Quoted full path");
            AssertEqual(string.Empty, AppSettings.NormalizeProcessName("   "), "Whitespace only");
        }

        private static void Test_GameGuard_FullscreenRect_DistinguishesMaximizedFromBorderless()
        {
            // Maximized window with taskbar on primary monitor (work area smaller than monitor) -> NOT fullscreen
            bool maxWithTaskbar = GameGuard.IsFullscreenRect(
                0, 0, 1920, 1032,
                0, 0, 1920, 1080,
                0, 0, 1920, 1032,
                true);
            AssertFalse(maxWithTaskbar, "Maximized window respecting taskbar must NOT be fullscreen");

            // Borderless fullscreen game covering taskbar on primary monitor -> IS fullscreen
            bool borderlessPrimary = GameGuard.IsFullscreenRect(
                0, 0, 1920, 1080,
                0, 0, 1920, 1080,
                0, 0, 1920, 1032,
                false);
            AssertTrue(borderlessPrimary, "Borderless fullscreen covering taskbar MUST be fullscreen");

            // Maximized normal app WITH WS_CAPTION on a secondary monitor with NO taskbar -> NOT fullscreen
            bool maxOnTaskbarlessMonitor = GameGuard.IsFullscreenRect(
                -1920, 0, 0, 1080,
                -1920, 0, 0, 1080,
                -1920, 0, 0, 1080,
                true);
            AssertFalse(maxOnTaskbarlessMonitor, "Normal maximized window with caption on taskbar-less monitor must NOT be fullscreen");

            // Borderless game WITHOUT WS_CAPTION on taskbar-less secondary monitor -> IS fullscreen
            bool borderlessOnTaskbarlessMonitor = GameGuard.IsFullscreenRect(
                -1920, 0, 0, 1080,
                -1920, 0, 0, 1080,
                -1920, 0, 0, 1080,
                false);
            AssertTrue(borderlessOnTaskbarlessMonitor, "Borderless game without caption on taskbar-less monitor MUST be fullscreen");
        }

        private static void Test_GameGuard_ProcessExclusion_CaseInsensitive()
        {
            List<string> list = new List<string> { "cs2.exe", "Dota2" };
            AssertTrue(GameGuard.IsProcessExcluded("CS2.EXE", list), "Exact case-insensitive match");
            AssertTrue(GameGuard.IsProcessExcluded(@"D:\Steam\dota2.exe", list), "Full path match without .exe in list");
            AssertFalse(GameGuard.IsProcessExcluded("explorer.exe", list), "Unlisted process should not match");
        }

        private static void Test_GameDetector_ParseSteamLibraryVdf_MultipleDrives()
        {
            string vdf = "\"libraryfolders\"\n{\n" +
                         "  \"0\" { \"path\" \"C:\\\\Program Files (x86)\\\\Steam\" }\n" +
                         "  \"1\" { \"path\" \"D:\\\\SteamLibrary\" }\n" +
                         "  \"2\" { \"path\" \"E:\\\\Games\\\\Steam\" }\n" +
                         "  \"3\" { \"path\" \"d:\\\\SteamLibrary\" }\n" +
                         "}";
            List<string> libs = GameDetector.ParseSteamLibraryPaths(vdf);
            AssertEqual(3, libs.Count, "Should parse 3 unique Steam library folders");
            AssertEqual(@"C:\Program Files (x86)\Steam", libs[0], "First library path");
            AssertEqual(@"D:\SteamLibrary", libs[1], "Second library path");
            AssertEqual(@"E:\Games\Steam", libs[2], "Third library path");
        }

        private static void Test_GameDetector_IsGameExecutablePath_DetectsGamesAndRejectsUtilities()
        {
            List<string> roots = new List<string> { @"F:\MyCustomLib\steamapps\common" };

            AssertTrue(GameDetector.IsGameExecutablePath(@"D:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe", roots), "Steam CS2 should be detected");
            AssertTrue(GameDetector.IsGameExecutablePath(@"C:\Program Files\Epic Games\Fortnite\FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe", roots), "Epic game should be detected");
            AssertTrue(GameDetector.IsGameExecutablePath(@"C:\Riot Games\VALORANT\live\VALORANT.exe", roots), "Riot game should be detected");
            AssertTrue(GameDetector.IsGameExecutablePath(@"D:\Games\Witcher3\bin\x64\witcher3.exe", roots), "Generic Games folder should be detected");
            AssertTrue(GameDetector.IsGameExecutablePath(@"F:\MyCustomLib\steamapps\common\Hades\x64\Hades.exe", roots), "Extra library root should be detected");

            AssertFalse(GameDetector.IsGameExecutablePath(@"D:\SteamLibrary\steamapps\common\wallpaper_engine\wallpaper64.exe", roots), "Wallpaper Engine must NOT be detected as game");
            AssertFalse(GameDetector.IsGameExecutablePath(@"D:\SteamLibrary\steamapps\common\Lossless Scaling\LosslessScaling.exe", roots), "Lossless Scaling must NOT be detected as game");
            AssertFalse(GameDetector.IsGameExecutablePath(@"C:\Program Files (x86)\Steam\steam.exe", roots), "Steam client must NOT be detected as game");
            AssertFalse(GameDetector.IsGameExecutablePath(@"C:\Program Files\Google\Chrome\Application\chrome.exe", roots), "Chrome must NOT be detected as game");
            AssertFalse(GameDetector.IsGameExecutablePath(@"D:\Games\SomeGame\unins000.exe", roots), "Uninstaller must NOT be detected as game");
            AssertFalse(GameDetector.IsGameExecutablePath(@"D:\Games\SomeGame\CrashReportClient.exe", roots), "Crash reporter must NOT be detected as game");
        }

        private static void Test_Settings_AutoExclusion_RespectsWhitelistOnRemoveAndManualReAdd()
        {
            AppSettings s = new AppSettings();
            AssertTrue(s.AddAutoExclusion("cs2.exe"), "First auto-add should succeed");
            AssertFalse(s.AddAutoExclusion("CS2.EXE"), "Duplicate auto-add should return false");
            AssertTrue(s.RemoveExclusion("cs2.exe"), "Removing exclusion should succeed");
            AssertEqual(0, s.ExcludedProcesses.Count, "Exclusion list should be empty after remove");
            AssertEqual(1, s.AutoExcludedWhitelist.Count, "Removed game should enter AutoExcludedWhitelist");

            AssertFalse(s.AddAutoExclusion("cs2.exe"), "Auto-detect must NOT re-add whitelisted game");

            AssertTrue(s.AddManualExclusion("cs2.exe"), "Manual re-add should succeed");
            AssertEqual(1, s.ExcludedProcesses.Count, "Manual re-add restores game to exclusions");
            AssertEqual(0, s.AutoExcludedWhitelist.Count, "Manual re-add clears whitelist entry");
        }

        private static void Test_Settings_LegacyJsonMissingNewFields_DefaultsAutoDetectTrue()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_legacy_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                // Simulates a v1.0 settings.json without AutoDetectGames or AutoExcludedWhitelist
                string legacyJson = "{\"CursorStyle\":\"MacOS\",\"Enabled\":true,\"ExcludedProcesses\":[\"dota2.exe\"],\"MaxScale\":4.5,\"PauseInFullscreen\":true,\"Sensitivity\":6}";
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(legacyJson));

                AppSettings loaded = AppSettings.Load(tempFile);
                AssertTrue(loaded.AutoDetectGames, "Missing AutoDetectGames in legacy JSON must default to true");
                AssertTrue(loaded.AutoExcludedWhitelist != null && loaded.AutoExcludedWhitelist.Count == 0, "Missing AutoExcludedWhitelist must default to empty list");
                AssertEqual("Auto", loaded.CursorStyle, "Legacy CursorStyle migrates to Auto");
                AssertEqual(6, loaded.Sensitivity, "Existing Sensitivity preserved");
                AssertEqual(1, loaded.ExcludedProcesses.Count, "Existing ExcludedProcesses preserved");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void Test_Settings_CursorStyle_AutoDefaultAndMigration()
        {
            AppSettings defaults = new AppSettings();
            AssertEqual("Auto", defaults.CursorStyle, "New settings default to Auto");
            AssertEqual("Auto", AppSettings.NormalizeCursorStyle("auto"), "Accepts Auto");
            AssertEqual("Auto", AppSettings.NormalizeCursorStyle("system"), "Migrates legacy System to Auto");
            AssertEqual("Auto", AppSettings.NormalizeCursorStyle("windows"), "Migrates legacy Windows to Auto");
            AssertEqual("Auto", AppSettings.NormalizeCursorStyle("MACOS"), "Migrates legacy MacOS to Auto");
            AssertEqual("Auto", AppSettings.NormalizeCursorStyle("unknown_style"), "Unknown falls back to Auto");
        }

        private static void Test_CustomCursorCapture_ClassifyCursorMode_AllCases()
        {
            AssertEqual(UserCursorMode.StandardWhite, CustomCursorCapture.ClassifyCursorMode(@"C:\Windows\cursors\aero_arrow.cur", 0), "Standard aero arrow");
            AssertEqual(UserCursorMode.StandardWhite, CustomCursorCapture.ClassifyCursorMode(@"C:\Windows\cursors\aero_arrow_l.cur", 1), "Standard large aero arrow");
            AssertEqual(UserCursorMode.StandardWhite, CustomCursorCapture.ClassifyCursorMode("", 0), "Empty path falls back to standard white");
            AssertEqual(UserCursorMode.CustomFile, CustomCursorCapture.ClassifyCursorMode(@"C:\Cursors\Bibata\pointer.cur", 0), "Custom .cur pack");
            AssertEqual(UserCursorMode.CustomFile, CustomCursorCapture.ClassifyCursorMode(@"C:\Windows\cursors\arrow_r.cur", 1), "Alternate Windows cursor file");
            AssertEqual(UserCursorMode.CustomFile, CustomCursorCapture.ClassifyCursorMode(@"C:\Cursors\Neon\arrow.ani", 0), "Custom animated .ani");
            AssertEqual(UserCursorMode.AccessibilityStyled, CustomCursorCapture.ClassifyCursorMode(@"C:\Windows\cursors\aero_arrow.cur", 2), "Windows 11 Black cursor");
            AssertEqual(UserCursorMode.AccessibilityStyled, CustomCursorCapture.ClassifyCursorMode(@"C:\Windows\cursors\aero_arrow.cur", 3), "Windows 11 Inverted cursor");
            AssertEqual(UserCursorMode.AccessibilityStyled, CustomCursorCapture.ClassifyCursorMode(@"C:\Windows\cursors\aero_arrow.cur", 4), "Windows 11 Custom Color cursor");
        }

        private static void Test_Settings_PortableModeResolution()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "shakecursor_portable_" + Guid.NewGuid().ToString("N"));
            string fakeAppData = Path.Combine(tempDir, "AppData");
            Directory.CreateDirectory(tempDir);
            try
            {
                string normalPath = AppSettings.ResolveSettingsPath(tempDir, fakeAppData);
                AssertEqual(Path.Combine(fakeAppData, "ShakeCursor", "settings.json"), normalPath, "Without portable.txt uses AppData");

                File.WriteAllText(Path.Combine(tempDir, "portable.txt"), "");
                string portablePath = AppSettings.ResolveSettingsPath(tempDir, fakeAppData);
                AssertEqual(Path.Combine(tempDir, "settings.json"), portablePath, "With portable.txt uses exe directory");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void Test_Settings_AutoAddedProcessesTracking()
        {
            AppSettings s = new AppSettings();
            AssertTrue(s.AddAutoExclusion("dota2.exe"), "Auto-add dota2");
            AssertTrue(s.IsAutoAdded("dota2.exe"), "dota2 tagged as auto-added");

            AssertTrue(s.AddManualExclusion("obs64.exe"), "Manual add obs64");
            AssertFalse(s.IsAutoAdded("obs64.exe"), "Manual item not tagged as auto-added");

            // Manual re-add of auto item clears auto tag
            s.AddManualExclusion("dota2.exe");
            AssertFalse(s.IsAutoAdded("dota2.exe"), "Manually promoted item loses auto tag");

            AssertTrue(s.AddAutoExclusion("cs2.exe"), "Auto-add cs2");
            AssertTrue(s.RemoveExclusion("cs2.exe"), "Remove cs2");
            AssertFalse(s.IsAutoAdded("cs2.exe"), "Removed item cleared from auto tags");
        }

        private static void Test_GameDetector_KnownProtectedGames()
        {
            AssertTrue(GameDetector.IsKnownProtectedGameExecutable("VALORANT-Win64-Shipping.exe"), "Valorant recognized");
            AssertTrue(GameDetector.IsKnownProtectedGameExecutable("cs2.exe"), "CS2 recognized");
            AssertTrue(GameDetector.IsKnownProtectedGameExecutable("FortniteClient-Win64-Shipping.exe"), "Fortnite recognized");
            AssertFalse(GameDetector.IsKnownProtectedGameExecutable("chrome.exe"), "Chrome rejected");
            AssertFalse(GameDetector.IsKnownProtectedGameExecutable("explorer.exe"), "Explorer rejected");
            AssertFalse(GameDetector.IsKnownProtectedGameExecutable("vgc.exe"), "Anti-cheat service rejected");
        }

        private static void Test_CustomCursorCapture_IsPixelArtBitmap()
        {
            using (Bitmap pixel = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                for (int y = 2; y < 18; y++)
                {
                    for (int x = 2; x < 10; x++)
                    {
                        pixel.SetPixel(x, y, x == 2 ? Color.FromArgb(255, 0, 0, 0) : Color.FromArgb(255, 255, 255, 255));
                    }
                }
                AssertTrue(CustomCursorCapture.IsPixelArtBitmap(pixel), "Hard-edged low-color bitmap should be detected as pixel-art");
            }

            using (Bitmap smooth = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < 20; y++)
                {
                    for (int x = 0; x < 20; x++)
                    {
                        smooth.SetPixel(x, y, Color.FromArgb(120, x * 10, y * 10, 200));
                    }
                }
                AssertFalse(CustomCursorCapture.IsPixelArtBitmap(smooth), "Anti-aliased multi-color bitmap must NOT be pixel-art");
            }
        }

        private static void Test_AppLogger_WritesAndRotates()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "shakecursor_log_" + Guid.NewGuid().ToString("N"));
            string logPath = Path.Combine(tempDir, "shake.log");
            Directory.CreateDirectory(tempDir);
            try
            {
                // Seed log > 50 KB to force rotation
                File.WriteAllText(logPath, new string('A', 52 * 1024));
                AppLogger.Initialize(logPath);
                AppLogger.LogInfo("Rotation check");

                AssertTrue(File.Exists(logPath + ".old"), "Oversized log rotated to .old");
                string newContent = File.ReadAllText(logPath);
                AssertTrue(newContent.Contains("Rotation check"), "New log entry written cleanly");
            }
            finally
            {
                AppLogger.Initialize(null);
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void Test_ShakeDetector_DynamicIntensityScaling()
        {
            ShakeDetector gentle = new ShakeDetector();
            double gentleIntensity = 0.0;
            long t = 1000;
            gentle.Feed(500, 500, 1.0, t, 5, false);
            for (int c = 1; c <= 6; c++)
            {
                double x = (c % 2 == 1) ? 590 : 500;
                for (int s = 1; s <= 4; s++)
                {
                    t += 12;
                    double prevX = (c % 2 == 1) ? 500 : 590;
                    ShakeResult r = gentle.Feed(prevX + (x - prevX) * (s / 4.0), 500, 1.0, t, 5, false);
                    if (r.Triggered && r.Intensity > gentleIntensity) gentleIntensity = r.Intensity;
                }
            }

            ShakeDetector vigorous = new ShakeDetector();
            double vigorousIntensity = 0.0;
            t = 1000;
            vigorous.Feed(500, 500, 1.0, t, 5, false);
            for (int c = 1; c <= 8; c++)
            {
                double x = (c % 2 == 1) ? 780 : 500;
                for (int s = 1; s <= 4; s++)
                {
                    t += 8;
                    double prevX = (c % 2 == 1) ? 500 : 780;
                    ShakeResult r = vigorous.Feed(prevX + (x - prevX) * (s / 4.0), 500, 1.0, t, 5, false);
                    if (r.Triggered && r.Intensity > vigorousIntensity) vigorousIntensity = r.Intensity;
                }
            }

            AssertTrue(gentleIntensity >= 0.48 && gentleIntensity < 0.90, "Gentle shake should yield partial intensity");
            AssertTrue(vigorousIntensity > gentleIntensity, "Vigorous shake must yield higher intensity than gentle shake");
            AssertEqual(1.0, vigorousIntensity, "Vigorous shake should reach max intensity 1.0");
        }

        private static void Test_Animation_BoostTarget_RampsUpWithoutShrinking()
        {
            AnimationStateMachine anim = new AnimationStateMachine();
            anim.Trigger(0, 2.5);
            anim.Update(120);
            AssertEqual(2.5, anim.CurrentScale, "Initial hold at 2.5x");

            // Lower boost must NOT shrink
            anim.BoostTarget(200, 2.0);
            AssertEqual(2.5, anim.Update(250), "Lower boost must not shrink current scale");

            // Higher boost ramps smoothly to 4.0x
            anim.BoostTarget(300, 4.0);
            double mid = anim.Update(345);
            AssertTrue(mid > 2.5 && mid < 4.0, "Higher boost ramps smoothly");
            double done = anim.Update(390);
            AssertEqual(4.0, done, "Boost completes at 4.0x");
        }

        private static void Test_DoubleTapDetector_CleanAndRejections()
        {
            DoubleTapDetector det = new DoubleTapDetector();

            // Clean double Ctrl tap -> trigger
            AssertFalse(det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 100), "First down");
            AssertFalse(det.FeedKey(DoubleTapDetector.VK_LCONTROL, true, 180), "First up");
            AssertFalse(det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 290), "Second down");
            AssertTrue(det.FeedKey(DoubleTapDetector.VK_LCONTROL, true, 360), "Second clean tap triggers");

            // Ctrl+C must NOT trigger
            det.Reset();
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 1000);
            det.FeedKey('C', false, 1030);
            det.FeedKey('C', true, 1060);
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, true, 1090);
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 1180);
            AssertFalse(det.FeedKey(DoubleTapDetector.VK_LCONTROL, true, 1240), "Ctrl+C followed by tap must NOT trigger");

            // Auto-repeat while holding Ctrl must NOT trigger
            det.Reset();
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 2000);
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 2300);
            AssertFalse(det.FeedKey(DoubleTapDetector.VK_LCONTROL, true, 2400), "Held Ctrl auto-repeat must NOT trigger");

            // Too slow gap (>320ms) must NOT trigger
            det.Reset();
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 3000);
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, true, 3060);
            det.FeedKey(DoubleTapDetector.VK_LCONTROL, false, 3450);
            AssertFalse(det.FeedKey(DoubleTapDetector.VK_LCONTROL, true, 3510), "Slow double tap must NOT trigger");
        }

        private static void Test_MonitorNavigator_WrapAndNegativeCoords()
        {
            List<MonitorBounds> single = new List<MonitorBounds> { new MonitorBounds(0, 0, 1920, 1080) };
            int tx;
            int ty;
            AssertFalse(MonitorNavigator.TryGetAdjacentMonitorCenter(single, 500, 500, 1, out tx, out ty), "Single monitor returns false");

            List<MonitorBounds> three = new List<MonitorBounds>
            {
                new MonitorBounds(1920, 0, 3840, 1080),
                new MonitorBounds(-1920, 0, 0, 1080),
                new MonitorBounds(0, 0, 1920, 1080)
            };

            // From center monitor right -> rightmost monitor
            AssertTrue(MonitorNavigator.TryGetAdjacentMonitorCenter(three, 960, 540, 1, out tx, out ty), "Jump right from center");
            AssertEqual(2880, tx, "Right monitor center X");
            AssertEqual(540, ty, "Right monitor center Y");

            // Wrap right from rightmost -> leftmost (-1920..0)
            AssertTrue(MonitorNavigator.TryGetAdjacentMonitorCenter(three, 2500, 500, 1, out tx, out ty), "Wrap right");
            AssertEqual(-960, tx, "Wrapped leftmost center X");

            // Wrap left from leftmost -> rightmost
            AssertTrue(MonitorNavigator.TryGetAdjacentMonitorCenter(three, -500, 500, -1, out tx, out ty), "Wrap left");
            AssertEqual(2880, tx, "Wrapped rightmost center X");
        }

        private static void Test_Localizer_ResolveAndKeyParity()
        {
            AssertEqual("ru", Localizer.ResolveLanguage("Auto", "ru"), "Auto resolves ru on Russian Windows");
            AssertEqual("en", Localizer.ResolveLanguage("Auto", "en"), "Auto resolves en on English Windows");
            AssertEqual("en", Localizer.ResolveLanguage("Auto", "de"), "Auto resolves en on other cultures");
            AssertEqual("ru", Localizer.ResolveLanguage("ru", "en"), "Explicit ru overrides system");
            AssertEqual("en", Localizer.ResolveLanguage("en", "ru"), "Explicit en overrides system");

            ICollection<string> ruKeys = Localizer.GetKeys("ru");
            ICollection<string> enKeys = Localizer.GetKeys("en");
            AssertEqual(ruKeys.Count, enKeys.Count, "RU and EN dictionaries must have identical key count");

            Localizer.SetLanguage("en");
            foreach (string key in ruKeys)
            {
                string val = Localizer.T(key);
                AssertTrue(!string.IsNullOrEmpty(val) && val != key, "Missing EN translation for key: " + key);
            }
            Localizer.SetLanguage("ru");
        }

        private static void Test_Settings_V12LegacyJson_DefaultsNewV13Fields()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_v12_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                string v12Json = "{\"AutoDetectGames\":true,\"CursorStyle\":\"Auto\",\"Enabled\":true,\"MaxScale\":4.0,\"PauseInFullscreen\":true,\"Sensitivity\":5}";
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(v12Json));

                AppSettings loaded = AppSettings.Load(tempFile);
                AssertEqual("Auto", loaded.Language, "Missing Language defaults to Auto");
                AssertFalse(loaded.DoubleCtrlLocate, "Missing DoubleCtrlLocate defaults to false");
                AssertTrue(loaded.MonitorTeleportHotkey, "Missing MonitorTeleportHotkey defaults to true");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }
    }
}
