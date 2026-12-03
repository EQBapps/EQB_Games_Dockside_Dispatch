using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KnotLoose.EditorTools
{
    /// <summary>
    /// Android test builds. Menu: KnotLoose > Build Android APK.
    /// Batch: -buildTarget Android -executeMethod KnotLoose.EditorTools.BuildTools.BuildAndroidApk
    /// Output: Builds/Android/KnotLoose-&lt;version&gt;-&lt;build&gt;.apk (debug-signed, for sideloading onto test phones).
    /// Play Store: KnotLoose > Build Play Store AAB (batch: -executeMethod KnotLoose.EditorTools.BuildTools.BuildPlayStoreAab), signed with the
    /// upload key described by a properties file outside the repo (see <see cref="SigningFile"/>).
    /// App Store: KnotLoose > Build iOS (Xcode project), run on the Mac with the project's platform set to iOS
    /// (batch: -buildTarget iOS -executeMethod KnotLoose.EditorTools.BuildTools.BuildIos). KnotLoose > Build iOS Simulator (Xcode
    /// project) makes a copy for Xcode's Simulator, to try every iPhone and iPad screen. See dockside-dispatch/BUILD_IOS.md.
    /// </summary>
    public static class BuildTools
    {
        [MenuItem("KnotLoose/Build Android APK")]
        public static void BuildAndroidApk() => Build(false);

        /// <summary>Development build that opens the LevelPlay Test Suite after ads initialize (validates real ad networks).</summary>
        [MenuItem("KnotLoose/Build Android APK (ad test suite)")]
        public static void BuildAndroidApkAdTest() => Build(true);

        /// <summary>Release-style build with the test tools (Go to level, Skip level, Sky preview) compiled in.</summary>
        [MenuItem("KnotLoose/Build Android APK (test tools)")]
        public static void BuildAndroidApkTestTools() => Build(false, testTools: true);

        /// <summary>The test tools with ads switched off (KNOTLOOSE_NO_ADS): play-testing without ads or consent questions.
        /// Batch: -executeMethod KnotLoose.EditorTools.BuildTools.BuildAndroidApkTestToolsNoAds</summary>
        [MenuItem("KnotLoose/Build Android APK (test tools, no ads)")]
        public static void BuildAndroidApkTestToolsNoAds() => Build(false, testTools: true, noAds: true);

        /// <summary>Signed app bundle for Google Play (upload key; Play App Signing re-signs it for players).</summary>
        [MenuItem("KnotLoose/Build Play Store AAB")]
        public static void BuildPlayStoreAab() => Build(false, store: true);

        /// <summary>
        /// The Xcode project for the App Store, in Builds/iOS/KnotLoose-&lt;version&gt;-&lt;build&gt;. Archive and upload it from Xcode.
        /// The iOS build steps (IosPostProcess, and the ad and analytics SDKs' own) only load while the platform is iOS,
        /// so from another platform this switches first and asks to be run again.
        /// </summary>
        [MenuItem("KnotLoose/Build iOS (Xcode project)")]
        public static void BuildIos() => BuildIosProject(false);

        /// <summary>
        /// The same Xcode project built for Xcode's Simulator (Builds/iOS/...-simulator), to try every iPhone and iPad
        /// screen size on the Mac. Not for upload. The project goes back to the device SDK afterwards.
        /// </summary>
        [MenuItem("KnotLoose/Build iOS Simulator (Xcode project)")]
        public static void BuildIosSimulator() => BuildIosProject(true);

        private static void BuildIosProject(bool simulator)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                Debug.LogWarning("[KnotLoose] Switched the project to iOS. When it has finished compiling, run the iOS build again.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            ProjectSetup.ConfigureSplash();
            ProjectSetup.ConfigureMobileRendering();
            ProjectSetup.ConfigureIos();

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "iOS",
                $"KnotLoose-{PlayerSettings.bundleVersion}-{PlayerSettings.iOS.buildNumber}{(simulator ? "-simulator" : "")}"));
            if (simulator)
            {
                PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
                PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.Universal;   // Apple silicon and Intel Macs
            }
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/_Game/Scenes/Main.unity" },
                    locationPathName = dir,
                    target = BuildTarget.iOS,
                    targetGroup = BuildTargetGroup.iOS,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                if (simulator) { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; AssetDatabase.SaveAssets(); }
            }
            var s = report.summary;
            Debug.Log($"[KnotLoose] iOS {(simulator ? "Simulator " : "")}build {s.result}: {dir} in {s.totalTime:mm\\:ss}, {s.totalErrors} errors, {s.totalWarnings} warnings. " +
                      (simulator ? "Next: open Unity-iPhone.xcworkspace, pick a simulator (e.g. iPhone SE, iPad Pro 13-inch) and Run."
                                 : "Next: pod install if needed, then open Unity-iPhone.xcworkspace in Xcode and Product > Archive."));
            Finish(s.result == BuildResult.Succeeded, true);
        }

        /// <summary>
        /// Upload-key properties file (storeFile, keyAlias, storePassword, keyPassword). Never committed: lives next to the keystore,
        /// default %USERPROFILE%/Documents/EQB_Keys/knot-loose-upload.properties, or the path in KNOTLOOSE_SIGNING.
        /// </summary>
        private static string SigningFile =>
            Environment.GetEnvironmentVariable("KNOTLOOSE_SIGNING") is { Length: > 0 } env ? env
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents", "EQB_Keys", "knot-loose-upload.properties");

        private static bool ApplyUploadKey()
        {
            string file = SigningFile;
            if (!File.Exists(file)) { Debug.LogError($"[KnotLoose] Signing properties not found: {file}"); return false; }
            var props = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(file))
            {
                var t = line.Trim();
                if (t.Length == 0 || t.StartsWith("#")) continue;
                int eq = t.IndexOf('=');
                if (eq > 0) props[t.Substring(0, eq).Trim()] = t.Substring(eq + 1).Trim();
            }
            if (!props.TryGetValue("storeFile", out var store) || !File.Exists(store)) { Debug.LogError($"[KnotLoose] Keystore not found: {store}"); return false; }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = store;
            PlayerSettings.Android.keystorePass = props["storePassword"];
            PlayerSettings.Android.keyaliasName = props["keyAlias"];
            PlayerSettings.Android.keyaliasPass = props["keyPassword"];
            return true;
        }

        /// <summary>Back to Unity's debug key so the keystore path never lands in ProjectSettings.asset.</summary>
        private static void ClearUploadKey()
        {
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = "";
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
        }

        /// <summary>Both APKs in one go (batch: -executeMethod KnotLoose.EditorTools.BuildTools.BuildAndroidBoth).</summary>
        public static void BuildAndroidBoth()
        {
            bool ok = Build(true, exitWhenDone: false) && Build(false, exitWhenDone: false);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Build(bool adTestSuite, bool exitWhenDone = true, bool testTools = false, bool store = false, bool noAds = false)
        {
            ProjectSetup.ConfigureSplash();
            ProjectSetup.ConfigureMobileRendering();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            EditorUserBuildSettings.buildAppBundle = store;      // APK for sideloading; the Play Store takes an AAB
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            ProjectSetup.ConfigureBigScreensAndTv();   // all orientations (phones locked at runtime), Android TV, ARM64 + ARMv7
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;   // Android 8.0+
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.useCustomKeystore = false;    // Unity's debug key for test APKs; store builds use the upload key below
            PlayerSettings.Android.bundleVersionCode = Math.Max(PlayerSettings.Android.bundleVersionCode, 1);
            ConfigureR8();

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(dir);
            string apk = Path.Combine(dir, $"KnotLoose-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}{(adTestSuite ? "-adtest" : "")}{(testTools ? "-testtools" : "")}{(noAds ? "-noads" : "")}.{(store ? "aab" : "apk")}");
            if (store)
            {
                if (adTestSuite || testTools || noAds) { Debug.LogError("[KnotLoose] Store builds can't include the ad test suite, test tools or the no-ads switch."); return Finish(false, exitWhenDone); }
                if (!ApplyUploadKey()) return Finish(false, exitWhenDone);
                // Native symbol tables inside the bundle, so Play Console can symbolicate crashes and ANRs.
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Main.unity" },
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = adTestSuite ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = testTools || noAds
                    ? (noAds ? (testTools ? new[] { "KNOTLOOSE_TEST_TOOLS", "KNOTLOOSE_NO_ADS" } : new[] { "KNOTLOOSE_NO_ADS" }) : new[] { "KNOTLOOSE_TEST_TOOLS" })
                    : null,
            };
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally { if (store) ClearUploadKey(); }
            var s = report.summary;
            Debug.Log($"[KnotLoose] Android build {s.result}: {apk} ({s.totalSize / (1024f * 1024f):0.0} MB) in {s.totalTime:mm\\:ss}, " +
                      $"{s.totalErrors} errors, {s.totalWarnings} warnings");
            return Finish(s.result == BuildResult.Succeeded, exitWhenDone);
        }

        /// <summary>
        /// R8 for release builds (store and test APKs alike, so what is tested is what ships): shrinks and optimizes the
        /// Java/Kotlin code. Assets/Plugins/Android/proguard-user.txt keeps what C# calls by name over JNI.
        /// </summary>
        private static void ConfigureR8()
        {
            PlayerSettings.Android.minifyRelease = true;
            PlayerSettings.Android.minifyDebug = false;   // development (ad test suite) builds stay unshrunk
            // "Custom Proguard File" (Assets/Plugins/Android/proguard-user.txt) and "Custom Launcher Gradle Template"
            // (launcherTemplate.gradle: resource shrinking with R8) have no public API.
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings.Length == 0) return;
            var so = new SerializedObject(settings[0]);
            bool changed = false;
            foreach (var name in new[] { "useCustomProguardFile", "useCustomLauncherGradleManifest" })
            {
                var prop = so.FindProperty(name);
                if (prop != null && !prop.boolValue) { prop.boolValue = true; changed = true; }
                else if (prop == null) Debug.LogWarning($"[Build] Player setting {name} not found.");
            }
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool Finish(bool ok, bool exitWhenDone)
        {
            if (exitWhenDone && Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
            return ok;
        }
    }
}
