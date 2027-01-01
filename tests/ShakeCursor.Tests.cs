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
            Run("Test_Animation_DismissFastOnClick_SmoothEaseOut", Test_Animation_DismissFastOnClick_SmoothEaseOut);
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
            Run("Test_AniCursorParser_ParsesValidRiffWithPaddingAndLoops", Test_AniCursorParser_ParsesValidRiffWithPaddingAndLoops);
            Run("Test_AniCursorParser_RejectsMalformedData", Test_AniCursorParser_RejectsMalformedData);
            Run("Test_ThemePalette_DeriveAccentColors_ContrastSafe", Test_ThemePalette_DeriveAccentColors_ContrastSafe);
            Run("Test_AppSettings_HoldPresetsAndV13LegacyJson", Test_AppSettings_HoldPresetsAndV13LegacyJson);
            Run("Test_Animation_CustomHoldAndPulseProgress", Test_Animation_CustomHoldAndPulseProgress);
            Run("Test_UpdateChecker_VersionComparisonAndJsonParsing", Test_UpdateChecker_VersionComparisonAndJsonParsing);
            Run("Test_UpdateChecker_ExtractAssetDownloadUrl_SetupPortableAndFallback", Test_UpdateChecker_ExtractAssetDownloadUrl_SetupPortableAndFallback);
            Run("Test_AppSettings_IsPortableMode_DetectsFlagFile", Test_AppSettings_IsPortableMode_DetectsFlagFile);
            Run("Test_AppSettings_V16RingColorAndClickHighlight_LegacyMigration", Test_AppSettings_V16RingColorAndClickHighlight_LegacyMigration);
            Run("Test_AppSettings_ExportImportAndReset_ValidatesBadJson", Test_AppSettings_ExportImportAndReset_ValidatesBadJson);
            Run("Test_ThemePalette_ResolveRingColor_AllPresetsAndRightClickContrast", Test_ThemePalette_ResolveRingColor_AllPresetsAndRightClickContrast);
            Run("Test_RawMouseStruct_X64LayoutOffsets", Test_RawMouseStruct_X64LayoutOffsets);
            Run("Test_AppSettings_ShowTrayIcon_DefaultAndLegacyJson", Test_AppSettings_ShowTrayIcon_DefaultAndLegacyJson);
            Run("Test_AppVersion_Formatting", Test_AppVersion_Formatting);
            Run("Test_ThemePalette_NormalizeAndCreate", Test_ThemePalette_NormalizeAndCreate);
            Run("Test_AppSettings_V17Fields_DefaultsAndLegacyJson", Test_AppSettings_V17Fields_DefaultsAndLegacyJson);
            Run("Test_SpotlightOpacity_BoundsAndMonotonicity", Test_SpotlightOpacity_BoundsAndMonotonicity);
            Run("Test_GameGuard_NotificationState_IgnoresBusyDuringSpotlight", Test_GameGuard_NotificationState_IgnoresBusyDuringSpotlight);
            Run("Test_GameGuard_ElevatedShellProcesses_Detected", Test_GameGuard_ElevatedShellProcesses_Detected);
            Run("Test_SpotlightRadialVeilFactor_SmoothAndBounded", Test_SpotlightRadialVeilFactor_SmoothAndBounded);
            Run("Test_AppSettings_HoldDurationMs_CustomRangeAndLegacyMigration", Test_AppSettings_HoldDurationMs_CustomRangeAndLegacyMigration);
            Run("Test_AppSettings_V18Fields_DefaultsLegacyAndRoundTrip", Test_AppSettings_V18Fields_DefaultsLegacyAndRoundTrip);
            Run("Test_AppSettings_StylePresets_ApplyAndDetectWithoutClobberingSystemSettings", Test_AppSettings_StylePresets_ApplyAndDetectWithoutClobberingSystemSettings);
            Run("Test_GameGuard_FullscreenBrowsers_AllowsBrowsersButSuppressesGamesAndD3D", Test_GameGuard_FullscreenBrowsers_AllowsBrowsersButSuppressesGamesAndD3D);
            Run("Test_CrosshairTipFactor_And_CompositePremulBgra_Invariants", Test_CrosshairTipFactor_And_CompositePremulBgra_Invariants);
            Run("Test_HotkeySpec_ParseFormatAndSafetyValidation", Test_HotkeySpec_ParseFormatAndSafetyValidation);
            Run("Test_AppSettings_V19Hotkeys_DefaultsLegacyRoundTripAndReset", Test_AppSettings_V19Hotkeys_DefaultsLegacyRoundTripAndReset);
            Run("Test_SecondaryCurtainAlpha_ParityWithPrimaryVeil", Test_SecondaryCurtainAlpha_ParityWithPrimaryVeil);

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

        private static void Test_Animation_DismissFastOnClick_SmoothEaseOut()
        {
            AnimationStateMachine anim = new AnimationStateMachine();
            anim.Trigger(0, 4.0);
            anim.Update(120);
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Should be holding");

            anim.DismissFast(200);
            AssertEqual(AnimationPhase.Shrinking, anim.Phase, "Fast dismiss should enter Shrinking");

            // Ease-out responds immediately on first frames (no ease-in stall)
            double early = anim.Update(225);
            AssertTrue(early < 3.0, "Ease-out click dismiss should start shrinking immediately");

            double mid = anim.Update(285);
            AssertTrue(mid > 1.0 && mid < early, "Should glide smoothly mid-way");

            double finished = anim.Update(370);
            AssertEqual(1.0, finished, "Smooth click shrink should finish in 170ms");
            AssertEqual(AnimationPhase.Idle, anim.Phase, "Phase should be Idle after smooth click shrink");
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

        private static void Test_AniCursorParser_ParsesValidRiffWithPaddingAndLoops()
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                // Placeholder RIFF header
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write((uint)0);
                bw.Write(Encoding.ASCII.GetBytes("ACON"));

                // anih chunk (36 bytes, jifRate = 6 -> 100ms)
                bw.Write(Encoding.ASCII.GetBytes("anih"));
                bw.Write((uint)36);
                bw.Write((uint)36); // cbSize
                bw.Write((uint)2);  // nFrames
                bw.Write((uint)3);  // nSteps
                bw.Write((uint)0);  // cx
                bw.Write((uint)0);  // cy
                bw.Write((uint)0);  // cBitCount
                bw.Write((uint)0);  // cPlanes
                bw.Write((uint)6);  // jifRate
                bw.Write((uint)1);  // flags

                // rate chunk (3 steps: 3, 6, 9 jiffies -> 50, 100, 150 ms)
                bw.Write(Encoding.ASCII.GetBytes("rate"));
                bw.Write((uint)12);
                bw.Write((uint)3);
                bw.Write((uint)6);
                bw.Write((uint)9);

                // seq chunk (0, 1, 0)
                bw.Write(Encoding.ASCII.GetBytes("seq "));
                bw.Write((uint)12);
                bw.Write((uint)0);
                bw.Write((uint)1);
                bw.Write((uint)0);

                // LIST fram with 2 icon blobs (first one odd length 5 bytes to test padding!)
                byte[] icon1 = new byte[] { 1, 2, 3, 4, 5 };
                byte[] icon2 = new byte[] { 6, 7, 8, 9 };
                uint framPayloadSize = 4 + (8 + 6) + (8 + 4);
                bw.Write(Encoding.ASCII.GetBytes("LIST"));
                bw.Write(framPayloadSize);
                bw.Write(Encoding.ASCII.GetBytes("fram"));

                bw.Write(Encoding.ASCII.GetBytes("icon"));
                bw.Write((uint)icon1.Length);
                bw.Write(icon1);
                bw.Write((byte)0); // RIFF word alignment pad

                bw.Write(Encoding.ASCII.GetBytes("icon"));
                bw.Write((uint)icon2.Length);
                bw.Write(icon2);

                byte[] bytes = ms.ToArray();
                uint totalRiffSize = (uint)(bytes.Length - 8);
                byte[] sizeBytes = BitConverter.GetBytes(totalRiffSize);
                Buffer.BlockCopy(sizeBytes, 0, bytes, 4, 4);

                ParsedAniData parsed = AniCursorParser.Parse(bytes);
                AssertTrue(parsed != null, "Valid RIFF ACON should parse");
                AssertEqual(2, parsed.IconBlobs.Count, "Two icon blobs extracted");
                AssertEqual(5, parsed.IconBlobs[0].Length, "First odd-sized blob preserved");
                AssertEqual(4, parsed.IconBlobs[1].Length, "Second blob preserved");
                AssertEqual(3, parsed.StepDurationsMs.Length, "Three steps from seq/rate");
                AssertEqual(50, parsed.StepDurationsMs[0], "Step 0 = 50ms");
                AssertEqual(100, parsed.StepDurationsMs[1], "Step 1 = 100ms");
                AssertEqual(150, parsed.StepDurationsMs[2], "Step 2 = 150ms");
                AssertEqual(1, parsed.StepFrameIndices[1], "Step 1 maps to frame 1");

                // Looping test: total cycle = 300ms
                AssertEqual(0, AniCursorParser.GetStepIndexAtMs(parsed.StepDurationsMs, 10), "At 10ms -> step 0");
                AssertEqual(1, AniCursorParser.GetStepIndexAtMs(parsed.StepDurationsMs, 80), "At 80ms -> step 1");
                AssertEqual(2, AniCursorParser.GetStepIndexAtMs(parsed.StepDurationsMs, 200), "At 200ms -> step 2");
                AssertEqual(0, AniCursorParser.GetStepIndexAtMs(parsed.StepDurationsMs, 310), "At 310ms wraps -> step 0");
            }
        }

        private static void Test_AniCursorParser_RejectsMalformedData()
        {
            AssertTrue(AniCursorParser.Parse(null) == null, "Null returns null");
            AssertTrue(AniCursorParser.Parse(new byte[] { 1, 2, 3 }) == null, "Too short returns null");
            AssertTrue(AniCursorParser.Parse(Encoding.ASCII.GetBytes("WAVEfmt     ")) == null, "Wrong header returns null");
        }

        private static void Test_ThemePalette_DeriveAccentColors_ContrastSafe()
        {
            System.Drawing.Color acc;
            System.Drawing.Color hov;
            System.Drawing.Color pre;
            System.Drawing.Color soft;

            // Very dark red in dark mode must be lightened to stay visible
            ThemePalette.DeriveAccentColors(System.Drawing.Color.FromArgb(40, 2, 2), true, out acc, out hov, out pre, out soft);
            AssertTrue(acc.GetBrightness() >= 0.50f, "Dark-mode accent must stay legible even for dark input");

            // Very bright yellow in light mode must be darkened for white-text button contrast
            ThemePalette.DeriveAccentColors(System.Drawing.Color.FromArgb(255, 255, 200), false, out acc, out hov, out pre, out soft);
            AssertTrue(acc.GetBrightness() <= 0.55f, "Light-mode accent must stay legible for white button text");

            // Grayscale accent falls back to crisp Fluent blue
            ThemePalette.DeriveAccentColors(System.Drawing.Color.FromArgb(120, 120, 120), true, out acc, out hov, out pre, out soft);
            AssertTrue(acc.B > acc.R + 40, "Grayscale accent falls back to blue");
        }

        private static void Test_AppSettings_HoldPresetsAndV13LegacyJson()
        {
            AssertEqual(250.0, AppSettings.GetHoldDurationMs("Fast"), "Fast preset = 250ms");
            AssertEqual(450.0, AppSettings.GetHoldDurationMs("Mac"), "Mac preset = 450ms");
            AssertEqual(800.0, AppSettings.GetHoldDurationMs("Long"), "Long preset = 800ms");
            AssertEqual("Mac", AppSettings.NormalizeHoldPreset("invalid"), "Unknown preset falls back to Mac");

            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_v13_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                string v13Json = "{\"AutoDetectGames\":true,\"CursorStyle\":\"Auto\",\"Enabled\":true,\"Language\":\"ru\",\"MaxScale\":4.0,\"Sensitivity\":5}";
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(v13Json));

                AppSettings loaded = AppSettings.Load(tempFile);
                AssertFalse(loaded.ShowLocateRing, "Missing ShowLocateRing defaults to false");
                AssertEqual("Mac", loaded.HoldDurationPreset, "Missing HoldDurationPreset defaults to Mac");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void Test_Animation_CustomHoldAndPulseProgress()
        {
            AnimationStateMachine anim = new AnimationStateMachine();
            anim.SetHoldDuration(250.0);
            anim.Trigger(0, 3.5);
            AssertEqual(0.0, anim.PulseProgress, "Pulse starts at 0.0");

            anim.Update(120);
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Enters holding at 120ms");
            AssertTrue(anim.PulseProgress > 0.25 && anim.PulseProgress < 0.45, "Pulse advances smoothly at 120ms");

            anim.Update(260);
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Still holding at 260ms (140ms into hold)");

            anim.Update(380);
            AssertEqual(AnimationPhase.Shrinking, anim.Phase, "Custom 250ms hold expires at 370ms (before 570ms)");
            AssertEqual(1.0, anim.PulseProgress, "Pulse completes at 1.0 after 360ms");
        }

        private static void Test_UpdateChecker_VersionComparisonAndJsonParsing()
        {
            AssertTrue(UpdateChecker.IsNewerVersion("1.4.0.0", "v1.5.0"), "v1.5.0 > 1.4.0.0");
            AssertTrue(UpdateChecker.IsNewerVersion("1.4.0.0", "v1.4.1-beta"), "v1.4.1-beta > 1.4.0.0");
            AssertFalse(UpdateChecker.IsNewerVersion("1.4.0.0", "v1.4.0"), "v1.4.0 == 1.4.0.0");
            AssertFalse(UpdateChecker.IsNewerVersion("1.4.0.0", "v1.3.9"), "v1.3.9 < 1.4.0.0");
            AssertFalse(UpdateChecker.IsNewerVersion("1.4.0.0", "not-a-version"), "Invalid tag returns false");

            string sampleJson = "{\"tag_name\":\"v1.5.0\",\"html_url\":\"https:\\/\\/github.com\\/SystemFix\\/ShakeCursor\\/releases\\/tag\\/v1.5.0\"}";
            AssertEqual("v1.5.0", UpdateChecker.ExtractJsonStringField(sampleJson, "tag_name"), "Extracts tag_name");
            AssertEqual("https://github.com/SystemFix/ShakeCursor/releases/tag/v1.5.0", UpdateChecker.ExtractJsonStringField(sampleJson, "html_url"), "Extracts and unescapes html_url");
        }

        private static void Test_UpdateChecker_ExtractAssetDownloadUrl_SetupPortableAndFallback()
        {
            string releaseJson =
                "{\"tag_name\":\"v1.6.0\",\"html_url\":\"https:\\/\\/github.com\\/SystemFix\\/ShakeCursor\\/releases\\/tag\\/v1.6.0\"," +
                "\"assets\":[" +
                "{\"browser_download_url\":\"https:\\/\\/github.com\\/SystemFix\\/ShakeCursor\\/releases\\/download\\/v1.6.0\\/ShakeCursor.exe\"}," +
                "{\"browser_download_url\":\"https:\\/\\/github.com\\/SystemFix\\/ShakeCursor\\/releases\\/download\\/v1.6.0\\/ShakeCursor-Setup.exe\"}" +
                "]}";

            string setupUrl = UpdateChecker.ExtractAssetDownloadUrl(releaseJson, false, "https://fallback");
            AssertEqual("https://github.com/SystemFix/ShakeCursor/releases/download/v1.6.0/ShakeCursor-Setup.exe", setupUrl, "Non-portable prefers Setup.exe");

            string portableUrl = UpdateChecker.ExtractAssetDownloadUrl(releaseJson, true, "https://fallback");
            AssertEqual("https://github.com/SystemFix/ShakeCursor/releases/download/v1.6.0/ShakeCursor.exe", portableUrl, "Portable prefers bare ShakeCursor.exe");

            string fallback = UpdateChecker.ExtractAssetDownloadUrl("{\"tag_name\":\"v1.6.0\"}", false, "https://fallback");
            AssertEqual("https://fallback", fallback, "Falls back to html_url when no assets match");
        }

        private static void Test_AppSettings_IsPortableMode_DetectsFlagFile()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "shakecursor_portflag_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                AssertFalse(AppSettings.IsPortableMode(tempDir), "No portable.txt -> false");
                File.WriteAllText(Path.Combine(tempDir, "portable.txt"), "");
                AssertTrue(AppSettings.IsPortableMode(tempDir), "portable.txt present -> true");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void Test_AppSettings_V16RingColorAndClickHighlight_LegacyMigration()
        {
            AssertEqual("Sapphire", AppSettings.NormalizeRingColorPreset(null), "Null preset -> Sapphire");
            AssertEqual("Emerald", AppSettings.NormalizeRingColorPreset("emerald"), "Case-insensitive Emerald");
            AssertEqual("Sapphire", AppSettings.NormalizeRingColorPreset("neon-pink"), "Unknown preset -> Sapphire");

            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_v15_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                string v15Json = "{\"AutoDetectGames\":true,\"Enabled\":true,\"MaxScale\":3.5,\"Sensitivity\":7,\"ShowLocateRing\":true}";
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(v15Json));

                AppSettings loaded = AppSettings.Load(tempFile);
                AssertFalse(loaded.ClickHighlight, "Legacy v1.5 JSON defaults ClickHighlight to false");
                AssertEqual("Sapphire", loaded.RingColorPreset, "Legacy v1.5 JSON defaults RingColorPreset to Sapphire");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void Test_AppSettings_ExportImportAndReset_ValidatesBadJson()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "shakecursor_prof_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string goodPath = Path.Combine(tempDir, "exported.json");
            string badPath = Path.Combine(tempDir, "bad.json");
            string foreignPath = Path.Combine(tempDir, "foreign.json");
            try
            {
                AppSettings s = new AppSettings();
                s.Sensitivity = 9;
                s.MaxScale = 5.5;
                s.ClickHighlight = true;
                s.RingColorPreset = "Emerald";
                s.HoldDurationPreset = "Long";

                AppSettings.Export(s, goodPath);

                AppSettings imported;
                string err;
                AssertTrue(AppSettings.TryImport(goodPath, out imported, out err), "Valid export imports cleanly");
                AssertEqual(9, imported.Sensitivity, "Imported Sensitivity preserved");
                AssertEqual(5.5, imported.MaxScale, "Imported MaxScale preserved");
                AssertTrue(imported.ClickHighlight, "Imported ClickHighlight preserved");
                AssertEqual("Emerald", imported.RingColorPreset, "Imported RingColorPreset preserved");
                AssertEqual("Long", imported.HoldDurationPreset, "Imported HoldDurationPreset preserved");

                imported.ResetToDefaults();
                AssertEqual(5, imported.Sensitivity, "Reset restores Sensitivity 5");
                AssertFalse(imported.ClickHighlight, "Reset restores ClickHighlight false");
                AssertEqual("Sapphire", imported.RingColorPreset, "Reset restores RingColorPreset Sapphire");

                File.WriteAllText(badPath, "not json at all");
                AssertFalse(AppSettings.TryImport(badPath, out imported, out err), "Garbage file rejected");

                File.WriteAllText(foreignPath, "{\"hello\":\"world\"}");
                AssertFalse(AppSettings.TryImport(foreignPath, out imported, out err), "Unrelated JSON rejected");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void Test_ThemePalette_ResolveRingColor_AllPresetsAndRightClickContrast()
        {
            ThemePalette dark = ThemePalette.CreateDark();
            Color sap = ThemePalette.ResolveRingColor("Sapphire", dark);
            Color wht = ThemePalette.ResolveRingColor("White", dark);
            Color emr = ThemePalette.ResolveRingColor("Emerald", dark);
            Color amb = ThemePalette.ResolveRingColor("Amber", dark);

            AssertEqual(dark.Accent.ToArgb(), sap.ToArgb(), "Sapphire matches theme accent");
            AssertTrue(wht.R > 230 && wht.G > 230 && wht.B > 230, "White preset is bright white");
            AssertTrue(emr.G > emr.R + 60, "Emerald preset is distinctly green");
            AssertTrue(amb.R > 220 && amb.G > 120 && amb.B < 60, "Amber preset is distinctly amber");

            Color rmbForSap = ThemePalette.ResolveRightClickColor("Sapphire");
            Color rmbForAmb = ThemePalette.ResolveRightClickColor("Amber");
            AssertTrue(rmbForSap.ToArgb() != sap.ToArgb(), "Right-click color differs from Sapphire LMB");
            AssertTrue(rmbForAmb.ToArgb() != amb.ToArgb(), "Right-click color differs from Amber LMB");
        }

        private static void Test_RawMouseStruct_X64LayoutOffsets()
        {
            int rawMouseSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.RAWMOUSE));
            AssertEqual(24, rawMouseSize, "RAWMOUSE size must be 24 bytes");
            int btnOffset = (int)System.Runtime.InteropServices.Marshal.OffsetOf(typeof(NativeMethods.RAWMOUSE), "usButtonFlags");
            AssertEqual(4, btnOffset, "RAWMOUSE.usButtonFlags offset must be 4");
            int headerSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.RAWINPUTHEADER));
            AssertEqual(24, headerSize, "x64 RAWINPUTHEADER size must be 24 bytes");
            int rawInputMouseSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.RAWINPUT_MOUSE));
            AssertEqual(48, rawInputMouseSize, "x64 RAWINPUT_MOUSE size must be 48 bytes");
        }

        private static void Test_AppSettings_ShowTrayIcon_DefaultAndLegacyJson()
        {
            AppSettings defaults = new AppSettings();
            AssertTrue(defaults.ShowTrayIcon, "Default ShowTrayIcon must be true");

            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_tray_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                string legacyJson = "{\"Enabled\":true,\"MaxScale\":4.0,\"Sensitivity\":5}";
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(legacyJson));

                AppSettings loadedLegacy = AppSettings.Load(tempFile);
                AssertTrue(loadedLegacy.ShowTrayIcon, "Legacy JSON missing ShowTrayIcon defaults to true");

                loadedLegacy.ShowTrayIcon = false;
                AppSettings.Save(loadedLegacy, tempFile);
                AppSettings reloaded = AppSettings.Load(tempFile);
                AssertFalse(reloaded.ShowTrayIcon, "Saved ShowTrayIcon=false persists across reload");

                reloaded.ResetToDefaults();
                AssertTrue(reloaded.ShowTrayIcon, "ResetToDefaults restores ShowTrayIcon=true");
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        private static void Test_AppVersion_Formatting()
        {
            AssertEqual("1.9.0.0", AppVersion.Full, "AppVersion.Full must match AssemblyInfo 1.9.0.0");
            AssertEqual("1.9.0", AppVersion.Display, "AppVersion.Display must be 1.9.0");
            AssertEqual("v1.9", AppVersion.Badge, "AppVersion.Badge must be v1.9 for build 0");

            AssertEqual("1.9.1.0", AppVersion.FormatFull(new Version(1, 9, 1, 0)), "FormatFull patch");
            AssertEqual("1.9.1", AppVersion.FormatDisplay(new Version(1, 9, 1, 0)), "FormatDisplay patch");
            AssertEqual("v1.9.1", AppVersion.FormatBadge(new Version(1, 9, 1, 0)), "FormatBadge patch");
            AssertEqual("v1.9", AppVersion.FormatBadge(new Version(1, 9, 0, 0)), "FormatBadge minor");
        }

        private static void Test_ThemePalette_NormalizeAndCreate()
        {
            AssertEqual("Auto", ThemePalette.NormalizeThemeMode(null), "null -> Auto");
            AssertEqual("Auto", ThemePalette.NormalizeThemeMode("unknown"), "unknown -> Auto");
            AssertEqual("Dark", ThemePalette.NormalizeThemeMode("dark"), "dark -> Dark");
            AssertEqual("Light", ThemePalette.NormalizeThemeMode("LIGHT"), "LIGHT -> Light");

            ThemePalette dark = ThemePalette.Create("Dark");
            AssertTrue(dark.IsDark, "Create('Dark') must produce dark palette");
            ThemePalette light = ThemePalette.Create("Light");
            AssertFalse(light.IsDark, "Create('Light') must produce light palette");
            ThemePalette auto = ThemePalette.Create("Auto");
            AssertEqual(ThemePalette.IsSystemDarkTheme(), auto.IsDark, "Create('Auto') must follow system theme");
        }

        private static void Test_AppSettings_V17Fields_DefaultsAndLegacyJson()
        {
            AppSettings defaults = new AppSettings();
            AssertEqual("Auto", defaults.ThemeMode, "Default ThemeMode must be Auto");
            AssertFalse(defaults.SpotlightOnLocate, "Default SpotlightOnLocate must be false");
            AssertTrue(defaults.QuickHotkeys, "Default QuickHotkeys must be true");

            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_v17_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                string legacyJson = "{\"Enabled\":true,\"MaxScale\":4.0,\"Sensitivity\":5}";
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(legacyJson));

                AppSettings loadedLegacy = AppSettings.Load(tempFile);
                AssertEqual("Auto", loadedLegacy.ThemeMode, "Legacy JSON ThemeMode defaults to Auto");
                AssertFalse(loadedLegacy.SpotlightOnLocate, "Legacy JSON SpotlightOnLocate defaults to false");
                AssertTrue(loadedLegacy.QuickHotkeys, "Legacy JSON QuickHotkeys defaults to true");

                loadedLegacy.ThemeMode = "Light";
                loadedLegacy.SpotlightOnLocate = true;
                loadedLegacy.QuickHotkeys = false;
                AppSettings.Save(loadedLegacy, tempFile);

                AppSettings reloaded = AppSettings.Load(tempFile);
                AssertEqual("Light", reloaded.ThemeMode, "Saved ThemeMode persists");
                AssertTrue(reloaded.SpotlightOnLocate, "Saved SpotlightOnLocate persists");
                AssertFalse(reloaded.QuickHotkeys, "Saved QuickHotkeys persists");

                AppSettings cloned = reloaded.Clone();
                AssertEqual("Light", cloned.ThemeMode, "Clone copies ThemeMode");
                AssertTrue(cloned.SpotlightOnLocate, "Clone copies SpotlightOnLocate");
                AssertFalse(cloned.QuickHotkeys, "Clone copies QuickHotkeys");

                string importFile = Path.Combine(Path.GetTempPath(), "shakecursor_v17_imp_" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    File.WriteAllBytes(importFile, Encoding.UTF8.GetBytes("{\"ThemeMode\":\"Dark\",\"SpotlightOnLocate\":true}"));
                    AppSettings imported;
                    string err;
                    AssertTrue(AppSettings.TryImport(importFile, out imported, out err), "TryImport recognizes v1.7 keys: " + (err ?? ""));
                    AssertEqual("Dark", imported.ThemeMode, "Imported ThemeMode matches");
                    AssertTrue(imported.SpotlightOnLocate, "Imported SpotlightOnLocate matches");
                }
                finally
                {
                    if (File.Exists(importFile)) File.Delete(importFile);
                }

                reloaded.ResetToDefaults();
                AssertEqual("Auto", reloaded.ThemeMode, "ResetToDefaults resets ThemeMode");
                AssertFalse(reloaded.SpotlightOnLocate, "ResetToDefaults resets SpotlightOnLocate");
                AssertTrue(reloaded.QuickHotkeys, "ResetToDefaults resets QuickHotkeys");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        private static void Test_SpotlightOpacity_BoundsAndMonotonicity()
        {
            double atBase = AnimationStateMachine.ComputeSpotlightOpacity(1.0, 4.0);
            AssertEqual(0.0, atBase, "Spotlight opacity at scale 1.0 must be 0.0");

            double prev = 0.0;
            double[] scales = new double[] { 1.0, 1.2, 1.5, 2.0, 2.5, 4.0, 6.0 };
            for (int i = 0; i < scales.Length; i++)
            {
                double op = AnimationStateMachine.ComputeSpotlightOpacity(scales[i], 4.0);
                AssertTrue(op >= 0.0 && op <= 1.0, "Spotlight opacity must stay in [0,1]");
                AssertTrue(op >= prev, "Spotlight opacity must be monotonic non-decreasing");
                prev = op;
            }

            AssertEqual(1.0, AnimationStateMachine.ComputeSpotlightOpacity(4.0, 4.0), "Spotlight opacity at maxScale must reach 1.0");
        }

        private static void Test_GameGuard_NotificationState_IgnoresBusyDuringSpotlight()
        {
            AssertTrue(GameGuard.IsNotificationStateFullscreenValue(NativeMethods.QUNS_BUSY, false), "QUNS_BUSY must suppress when Spotlight is hidden");
            AssertFalse(GameGuard.IsNotificationStateFullscreenValue(NativeMethods.QUNS_BUSY, true), "QUNS_BUSY must be ignored while Spotlight overlay is visible");
            AssertTrue(GameGuard.IsNotificationStateFullscreenValue(NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN, true), "D3D fullscreen must still suppress even with ignoreBusy");
            AssertTrue(GameGuard.IsNotificationStateFullscreenValue(NativeMethods.QUNS_PRESENTATION_MODE, true), "Presentation mode must still suppress even with ignoreBusy");
            AssertFalse(GameGuard.IsNotificationStateFullscreenValue(5, false), "QUNS_ACCEPTS_NOTIFICATIONS must not suppress");
        }

        private static void Test_GameGuard_ElevatedShellProcesses_Detected()
        {
            AssertTrue(GameGuard.IsElevatedShellProcess("StartMenuExperienceHost.exe"), "StartMenuExperienceHost.exe must be detected");
            AssertTrue(GameGuard.IsElevatedShellProcess("searchhost.exe"), "searchhost.exe must be detected");
            AssertTrue(GameGuard.IsElevatedShellProcess(@"C:\Windows\SystemApps\ShellExperienceHost.exe"), "Full path to ShellExperienceHost.exe must be detected");
            AssertTrue(GameGuard.IsElevatedShellProcess("SearchApp"), "SearchApp without .exe must be detected");
            AssertFalse(GameGuard.IsElevatedShellProcess("explorer.exe"), "explorer.exe must NOT be treated as elevated Start overlay");
            AssertFalse(GameGuard.IsElevatedShellProcess("notepad.exe"), "notepad.exe must NOT be treated as elevated Start overlay");
        }

        private static void Test_SpotlightRadialVeilFactor_SmoothAndBounded()
        {
            AssertEqual(0.0, AnimationStateMachine.ComputeRadialVeilFactor(0.0, 60.0, 120.0), "Center must be fully transparent");
            AssertEqual(0.0, AnimationStateMachine.ComputeRadialVeilFactor(60.0, 60.0, 120.0), "Inner radius edge must be 0.0");
            AssertEqual(1.0, AnimationStateMachine.ComputeRadialVeilFactor(120.0, 60.0, 120.0), "Outer radius edge must be 1.0");
            AssertEqual(1.0, AnimationStateMachine.ComputeRadialVeilFactor(200.0, 60.0, 120.0), "Beyond outer radius must be 1.0");
            AssertEqual(0.0, AnimationStateMachine.ComputeRadialVeilFactor(80.0, 100.0, 100.0), "Degenerate radii inside must return 0.0");
            AssertEqual(1.0, AnimationStateMachine.ComputeRadialVeilFactor(105.0, 100.0, 100.0), "Degenerate radii outside must return 1.0");

            double prev = 0.0;
            for (int r = 61; r <= 120; r++)
            {
                double v = AnimationStateMachine.ComputeRadialVeilFactor(r, 60.0, 120.0);
                AssertTrue(v >= prev && v <= 1.0, "Radial veil factor must be monotonic non-decreasing in [0,1]");
                prev = v;
            }
        }

        private static void Test_AppSettings_HoldDurationMs_CustomRangeAndLegacyMigration()
        {
            AppSettings defaults = new AppSettings();
            AssertEqual(450, defaults.HoldDurationMs, "Default HoldDurationMs must be 450");
            AssertEqual(450.0, defaults.GetEffectiveHoldDurationMs(), "Default effective hold must be 450.0");

            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_holdms_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                // Legacy JSON with preset only -> migrates to corresponding ms
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes("{\"HoldDurationPreset\":\"Fast\"}"));
                AppSettings legacyFast = AppSettings.Load(tempFile);
                AssertEqual(250, legacyFast.HoldDurationMs, "Legacy Fast preset migrates to 250ms");

                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes("{\"HoldDurationPreset\":\"Long\"}"));
                AppSettings legacyLong = AppSettings.Load(tempFile);
                AssertEqual(800, legacyLong.HoldDurationMs, "Legacy Long preset migrates to 800ms");

                // Clamping bounds
                legacyLong.HoldDurationMs = 50;
                legacyLong.Normalize();
                AssertEqual(150, legacyLong.HoldDurationMs, "HoldDurationMs clamps minimum to 150");

                legacyLong.HoldDurationMs = 9000;
                legacyLong.Normalize();
                AssertEqual(1500, legacyLong.HoldDurationMs, "HoldDurationMs clamps maximum to 1500");

                // Custom duration round-trip save/load & import
                legacyLong.HoldDurationMs = 1150;
                AppSettings.Save(legacyLong, tempFile);
                AppSettings reloaded = AppSettings.Load(tempFile);
                AssertEqual(1150, reloaded.HoldDurationMs, "Custom 1150ms persists across reload");

                AppSettings imported;
                string err;
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes("{\"HoldDurationMs\":1250}"));
                AssertTrue(AppSettings.TryImport(tempFile, out imported, out err), "TryImport recognizes HoldDurationMs");
                AssertEqual(1250, imported.HoldDurationMs, "Imported HoldDurationMs matches 1250");

                imported.ResetToDefaults();
                AssertEqual(450, imported.HoldDurationMs, "ResetToDefaults restores HoldDurationMs=450");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }

            // Animation state machine honors 1500ms hold duration
            AnimationStateMachine anim = new AnimationStateMachine();
            anim.SetHoldDuration(1500.0);
            anim.Trigger(0, 4.0);
            anim.Update(200);
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Should be holding at 200ms");
            anim.Update(1400);
            AssertEqual(AnimationPhase.Holding, anim.Phase, "Should still be holding at 1400ms (1200ms hold)");
            anim.Update(1750);
            AssertEqual(AnimationPhase.Shrinking, anim.Phase, "Should begin shrinking after 1500ms hold elapsed");
        }

        private static void Test_AppSettings_V18Fields_DefaultsLegacyAndRoundTrip()
        {
            AppSettings defaults = new AppSettings();
            AssertTrue(defaults.AllowFullscreenBrowsers, "Default AllowFullscreenBrowsers must be true");
            AssertFalse(defaults.CrosshairOnLocate, "Default CrosshairOnLocate must be false");
            AssertFalse(defaults.LocateOnWake, "Default LocateOnWake must be false");

            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_v18_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                // Legacy v1.7 JSON without v1.8 keys
                string legacyJson = "{\"Enabled\":true,\"MaxScale\":4.0,\"Sensitivity\":5,\"SpotlightOnLocate\":true}";
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(legacyJson));

                AppSettings legacy = AppSettings.Load(tempFile);
                AssertTrue(legacy.AllowFullscreenBrowsers, "Legacy JSON AllowFullscreenBrowsers defaults to true");
                AssertFalse(legacy.CrosshairOnLocate, "Legacy JSON CrosshairOnLocate defaults to false");
                AssertFalse(legacy.LocateOnWake, "Legacy JSON LocateOnWake defaults to false");

                legacy.AllowFullscreenBrowsers = false;
                legacy.CrosshairOnLocate = true;
                legacy.LocateOnWake = true;
                AppSettings.Save(legacy, tempFile);

                AppSettings reloaded = AppSettings.Load(tempFile);
                AssertFalse(reloaded.AllowFullscreenBrowsers, "Saved AllowFullscreenBrowsers persists");
                AssertTrue(reloaded.CrosshairOnLocate, "Saved CrosshairOnLocate persists");
                AssertTrue(reloaded.LocateOnWake, "Saved LocateOnWake persists");

                AppSettings cloned = reloaded.Clone();
                AssertFalse(cloned.AllowFullscreenBrowsers, "Clone copies AllowFullscreenBrowsers");
                AssertTrue(cloned.CrosshairOnLocate, "Clone copies CrosshairOnLocate");
                AssertTrue(cloned.LocateOnWake, "Clone copies LocateOnWake");

                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes("{\"CrosshairOnLocate\":true,\"LocateOnWake\":true,\"AllowFullscreenBrowsers\":false}"));
                AppSettings imported;
                string err;
                AssertTrue(AppSettings.TryImport(tempFile, out imported, out err), "TryImport recognizes v1.8 keys: " + (err ?? ""));
                AssertTrue(imported.CrosshairOnLocate && imported.LocateOnWake && !imported.AllowFullscreenBrowsers, "Imported v1.8 fields match");

                imported.ResetToDefaults();
                AssertTrue(imported.AllowFullscreenBrowsers, "ResetToDefaults restores AllowFullscreenBrowsers=true");
                AssertFalse(imported.CrosshairOnLocate, "ResetToDefaults restores CrosshairOnLocate=false");
                AssertFalse(imported.LocateOnWake, "ResetToDefaults restores LocateOnWake=false");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        private static void Test_AppSettings_StylePresets_ApplyAndDetectWithoutClobberingSystemSettings()
        {
            AppSettings s = new AppSettings();
            s.AutoStart = true;
            s.Language = "en";
            s.ThemeMode = "Light";
            s.ShowTrayIcon = false;
            s.Enabled = false;
            s.PauseInFullscreen = false;
            s.AllowFullscreenBrowsers = false;
            s.AutoDetectGames = false;
            s.MonitorTeleportHotkey = false;
            s.QuickHotkeys = false;
            s.RingColorPreset = "Emerald";
            s.AddManualExclusion("doom.exe");

            s.ApplyStylePreset("Mac");
            AssertEqual("Mac", s.GetMatchingStylePreset(), "Mac preset detected");
            AssertEqual(5, s.Sensitivity, "Mac sensitivity");
            AssertEqual(4.0, s.MaxScale, "Mac max scale");
            AssertEqual(450, s.HoldDurationMs, "Mac hold duration");
            AssertFalse(s.ShowLocateRing || s.SpotlightOnLocate || s.CrosshairOnLocate || s.ClickHighlight, "Mac disables extra effects");

            s.ApplyStylePreset("Ultra");
            AssertEqual("Ultra", s.GetMatchingStylePreset(), "Ultra preset detected");
            AssertEqual(6, s.Sensitivity, "Ultra sensitivity");
            AssertEqual(5.0, s.MaxScale, "Ultra max scale");
            AssertEqual(650, s.HoldDurationMs, "Ultra hold duration");
            AssertTrue(s.ShowLocateRing && s.SpotlightOnLocate && s.CrosshairOnLocate && s.DoubleCtrlLocate && s.LocateOnWake, "Ultra enables multi-monitor helpers");
            AssertFalse(s.ClickHighlight, "Ultra leaves ClickHighlight off");

            s.ApplyStylePreset("Presentation");
            AssertEqual("Presentation", s.GetMatchingStylePreset(), "Presentation preset detected");
            AssertEqual(5, s.Sensitivity, "Presentation sensitivity");
            AssertEqual(4.5, s.MaxScale, "Presentation max scale");
            AssertEqual(700, s.HoldDurationMs, "Presentation hold duration");
            AssertTrue(s.ShowLocateRing && s.SpotlightOnLocate && s.ClickHighlight && s.DoubleCtrlLocate, "Presentation enables demo helpers");
            AssertFalse(s.CrosshairOnLocate, "Presentation disables crosshair");

            // Ensure non-visual settings were NEVER clobbered
            AssertTrue(s.AutoStart, "AutoStart preserved");
            AssertEqual("en", s.Language, "Language preserved");
            AssertEqual("Light", s.ThemeMode, "ThemeMode preserved");
            AssertFalse(s.ShowTrayIcon, "ShowTrayIcon preserved");
            AssertFalse(s.Enabled, "Enabled preserved");
            AssertFalse(s.PauseInFullscreen, "PauseInFullscreen preserved");
            AssertFalse(s.AllowFullscreenBrowsers, "AllowFullscreenBrowsers preserved");
            AssertFalse(s.AutoDetectGames, "AutoDetectGames preserved");
            AssertFalse(s.MonitorTeleportHotkey, "MonitorTeleportHotkey preserved");
            AssertFalse(s.QuickHotkeys, "QuickHotkeys preserved");
            AssertEqual("Emerald", s.RingColorPreset, "RingColorPreset preserved");
            AssertEqual(1, s.ExcludedProcesses.Count, "Exclusions preserved");

            // Tweaking one property leaves no matching preset
            s.MaxScale = 5.5;
            AssertEqual<string>(null, s.GetMatchingStylePreset(), "Custom tweak returns null preset match");
        }

        private static void Test_GameGuard_FullscreenBrowsers_AllowsBrowsersButSuppressesGamesAndD3D()
        {
            AssertTrue(GameGuard.IsKnownBrowserProcess("chrome.exe"), "chrome.exe recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess("msedge.exe"), "msedge.exe recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess("firefox.exe"), "firefox.exe recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess("browser.exe"), "Yandex browser.exe recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess(@"C:\Users\Test\AppData\Local\Programs\Opera GX\opera_gx.exe"), "Full path Opera GX recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess("brave.exe"), "brave.exe recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess("vivaldi.exe"), "vivaldi.exe recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess("arc.exe"), "arc.exe recognized");
            AssertTrue(GameGuard.IsKnownBrowserProcess("zen.exe"), "zen.exe recognized");

            AssertFalse(GameGuard.IsKnownBrowserProcess("vlc.exe"), "VLC media player is not a browser");
            AssertFalse(GameGuard.IsKnownBrowserProcess("cs2.exe"), "CS2 is not a browser");
            AssertFalse(GameGuard.IsKnownBrowserProcess("powerpnt.exe"), "PowerPoint is not a browser");

            // PauseInFullscreen=false never suppresses
            AssertFalse(GameGuard.ShouldSuppressForFullscreen(false, false, "cs2.exe", NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN, false, true), "Disabled PauseInFullscreen never suppresses");

            // Fullscreen browser with QUNS_BUSY + fullscreen rect: ALLOWED when AllowFullscreenBrowsers=true
            AssertFalse(GameGuard.ShouldSuppressForFullscreen(true, true, "browser.exe", NativeMethods.QUNS_BUSY, false, true), "Allowed fullscreen browser ignores QUNS_BUSY and fullscreen rect");
            AssertTrue(GameGuard.ShouldSuppressForFullscreen(true, false, "browser.exe", NativeMethods.QUNS_BUSY, false, true), "Disabling AllowFullscreenBrowsers restores pause for browser");

            // Exclusive D3D fullscreen and presentation mode ALWAYS suppress even for browsers
            AssertTrue(GameGuard.ShouldSuppressForFullscreen(true, true, "chrome.exe", NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN, true, false), "D3D fullscreen always suppresses");
            AssertTrue(GameGuard.ShouldSuppressForFullscreen(true, true, "chrome.exe", NativeMethods.QUNS_PRESENTATION_MODE, true, false), "Presentation mode always suppresses");

            // Non-browser fullscreen app ALWAYS suppresses
            AssertTrue(GameGuard.ShouldSuppressForFullscreen(true, true, "vlc.exe", 5, false, true), "Fullscreen video player still suppresses");
            AssertTrue(GameGuard.ShouldSuppressForFullscreen(true, true, "cs2.exe", NativeMethods.QUNS_BUSY, false, true), "Fullscreen game still suppresses");
        }

        private static void Test_CrosshairTipFactor_And_CompositePremulBgra_Invariants()
        {
            AssertEqual(0.0, AnimationStateMachine.ComputeCrosshairTipFactor(0.0, 40.0, 24.0), "Inside gap must be 0");
            AssertEqual(0.0, AnimationStateMachine.ComputeCrosshairTipFactor(40.0, 40.0, 24.0), "Gap boundary must be 0");
            AssertEqual(1.0, AnimationStateMachine.ComputeCrosshairTipFactor(64.0, 40.0, 24.0), "Beyond fade must be 1");
            AssertEqual(1.0, AnimationStateMachine.ComputeCrosshairTipFactor(200.0, 40.0, 24.0), "Far beyond fade must be 1");

            double prev = 0.0;
            for (int d = 41; d <= 64; d++)
            {
                double v = AnimationStateMachine.ComputeCrosshairTipFactor(d, 40.0, 24.0);
                AssertTrue(v >= prev && v <= 1.0, "Tip factor monotonic in [0,1]");
                prev = v;
            }

            int transparent = 0;
            int whiteHalf = AnimationStateMachine.MakePremulBgra(128, 255, 255, 255);
            int blueFull = AnimationStateMachine.MakePremulBgra(255, 47, 124, 246);
            int dimBg = AnimationStateMachine.MakePremulBgra(148, 8, 10, 16);

            AssertEqual(dimBg, AnimationStateMachine.CompositePremulBgra(transparent, dimBg), "Zero alpha src preserves dst");
            AssertEqual(blueFull, AnimationStateMachine.CompositePremulBgra(blueFull, dimBg), "Opaque src replaces dst");
            AssertEqual(whiteHalf, AnimationStateMachine.CompositePremulBgra(whiteHalf, transparent), "Src over transparent equals src");

            int[] samples = new int[] { transparent, whiteHalf, blueFull, dimBg, AnimationStateMachine.MakePremulBgra(190, 34, 197, 94), AnimationStateMachine.MakePremulBgra(85, 18, 18, 24) };
            for (int i = 0; i < samples.Length; i++)
            {
                for (int j = 0; j < samples.Length; j++)
                {
                    int blended = AnimationStateMachine.CompositePremulBgra(samples[i], samples[j]);
                    int a = (blended >> 24) & 0xFF;
                    int r = (blended >> 16) & 0xFF;
                    int g = (blended >> 8) & 0xFF;
                    int b = blended & 0xFF;
                    AssertTrue(r <= a && g <= a && b <= a, "Premultiplied invariant R,G,B <= A violated");
                }
            }
        }

        private static void Test_HotkeySpec_ParseFormatAndSafetyValidation()
        {
            HotkeySpec spec;
            AssertTrue(HotkeySpec.TryParse("Ctrl+Alt+P", out spec), "Parse Ctrl+Alt+P");
            AssertEqual("Ctrl+Alt+P", spec.FormatCanonical(), "Canonical Ctrl+Alt+P");
            AssertEqual("Ctrl + Alt + P", spec.FormatDisplay(), "Display Ctrl + Alt + P");

            AssertTrue(HotkeySpec.TryParse("ctrl + alt + left", out spec), "Parse case-insensitive Ctrl+Alt+Left");
            AssertEqual("Ctrl+Alt+Left", spec.FormatCanonical(), "Canonical Left");
            AssertEqual("Ctrl + Alt + \u2190", spec.FormatDisplay(), "Pretty arrow display");

            AssertTrue(HotkeySpec.TryParse("Ctrl+Shift+F9", out spec), "Parse Ctrl+Shift+F9");
            AssertEqual("Ctrl+Shift+F9", spec.FormatCanonical(), "Canonical F9");

            AssertTrue(HotkeySpec.TryParse("Shift+F10", out spec), "Bare Shift+F10 allowed");
            AssertTrue(HotkeySpec.TryParse("Alt+Space", out spec), "Alt+Space allowed");

            AssertFalse(HotkeySpec.TryParse("P", out spec), "Bare letter rejected");
            AssertFalse(HotkeySpec.TryParse("Shift+A", out spec), "Bare Shift+letter rejected");
            AssertFalse(HotkeySpec.TryParse("Ctrl+Alt", out spec), "Modifier-only rejected");
            AssertFalse(HotkeySpec.TryParse("", out spec), "Empty rejected");
            AssertFalse(HotkeySpec.TryParse("Ctrl+Alt+Escape", out spec), "Escape rejected");

            AssertFalse(HotkeySpec.TryFromKeyInput(true, false, false, 0x11, out spec), "Modifier VK rejected in TryFromKeyInput");
            AssertFalse(HotkeySpec.TryFromKeyInput(false, false, true, 'A', out spec), "Bare Shift+A rejected in TryFromKeyInput");
            AssertFalse(HotkeySpec.TryFromKeyInput(true, true, false, 0x1B, out spec), "Escape rejected in TryFromKeyInput");
            AssertTrue(HotkeySpec.TryFromKeyInput(true, true, false, 'K', out spec), "Ctrl+Alt+K accepted");
            AssertEqual("Ctrl+Alt+K", spec.FormatCanonical(), "Captured canonical Ctrl+Alt+K");
        }

        private static void Test_AppSettings_V19Hotkeys_DefaultsLegacyRoundTripAndReset()
        {
            AppSettings defaults = new AppSettings();
            AssertEqual("Ctrl+Alt+P", defaults.HotkeyPause, "Default HotkeyPause");
            AssertEqual("Ctrl+Alt+S", defaults.HotkeySettings, "Default HotkeySettings");
            AssertEqual("Ctrl+Alt+Left", defaults.HotkeyTeleportLeft, "Default HotkeyTeleportLeft");
            AssertEqual("Ctrl+Alt+Right", defaults.HotkeyTeleportRight, "Default HotkeyTeleportRight");

            string tempFile = Path.Combine(Path.GetTempPath(), "shakecursor_v19_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                // Legacy JSON without Hotkey* keys
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes("{\"Enabled\":true,\"Sensitivity\":5}"));
                AppSettings legacy = AppSettings.Load(tempFile);
                AssertEqual("Ctrl+Alt+P", legacy.HotkeyPause, "Legacy HotkeyPause default");
                AssertEqual("Ctrl+Alt+Left", legacy.HotkeyTeleportLeft, "Legacy HotkeyTeleportLeft default");

                // Save custom & invalid fallback
                legacy.HotkeyPause = "Ctrl+Shift+F9";
                legacy.HotkeySettings = "invalid_key";
                legacy.HotkeyTeleportLeft = "Alt+Q";
                legacy.HotkeyTeleportRight = "Alt+E";
                AppSettings.Save(legacy, tempFile);

                AppSettings reloaded = AppSettings.Load(tempFile);
                AssertEqual("Ctrl+Shift+F9", reloaded.HotkeyPause, "Custom HotkeyPause persisted");
                AssertEqual("Ctrl+Alt+S", reloaded.HotkeySettings, "Invalid hotkey falls back to default");
                AssertEqual("Alt+Q", reloaded.HotkeyTeleportLeft, "Custom HotkeyTeleportLeft persisted");
                AssertEqual("Alt+E", reloaded.HotkeyTeleportRight, "Custom HotkeyTeleportRight persisted");

                AppSettings cloned = reloaded.Clone();
                AssertEqual("Ctrl+Shift+F9", cloned.HotkeyPause, "Clone copies HotkeyPause");
                AssertEqual("Alt+E", cloned.HotkeyTeleportRight, "Clone copies HotkeyTeleportRight");

                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes("{\"HotkeyPause\":\"Ctrl+Shift+P\"}"));
                AppSettings imported;
                string err;
                AssertTrue(AppSettings.TryImport(tempFile, out imported, out err), "TryImport recognizes v1.9 hotkey keys");
                AssertEqual("Ctrl+Shift+P", imported.HotkeyPause, "Imported HotkeyPause matches");

                imported.ResetToDefaults();
                AssertEqual("Ctrl+Alt+P", imported.HotkeyPause, "ResetToDefaults restores HotkeyPause");
                AssertEqual("Ctrl+Alt+Right", imported.HotkeyTeleportRight, "ResetToDefaults restores HotkeyTeleportRight");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        private static void Test_SecondaryCurtainAlpha_ParityWithPrimaryVeil()
        {
            AssertEqual((byte)0, AnimationStateMachine.ComputeSecondaryCurtainAlpha(0, 148), "Zero opacity gives 0 curtain alpha");
            AssertEqual((byte)148, AnimationStateMachine.ComputeSecondaryCurtainAlpha(255, 148), "Full opacity matches MaxAlpha=148");

            byte prev = 0;
            for (int a = 0; a <= 255; a += 15)
            {
                byte cur = AnimationStateMachine.ComputeSecondaryCurtainAlpha((byte)a, 148);
                AssertTrue(cur >= prev && cur <= 148, "Curtain alpha monotonic in [0,148]");
                prev = cur;
            }
        }
    }
}
