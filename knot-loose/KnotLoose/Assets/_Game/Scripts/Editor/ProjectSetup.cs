using System.IO;
using KnotLoose.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KnotLoose.EditorTools
{
    /// <summary>
    /// One-click (or batch-mode) project setup: Main scene, build settings and app identity, every screen size, iOS.
    /// Menu: KnotLoose > Setup Project. Batch: -executeMethod KnotLoose.EditorTools.ProjectSetup.Run
    /// Adapted from Dockside Dispatch's. Ads, analytics and Play Games stay off until Knot Loose's own keys are filled in
    /// below (PLAN.md, "Needed from the team").
    /// </summary>
    public static class ProjectSetup
    {
        public const string CompanyName = "EQB Business Solutions";
        public const string ProductName = "Knot Loose";
        public const string BundleId = "com.eqbbusiness.knotloose";
        public const string Version = "1.0.1";
        public const int BuildNumber = 9;   // Android version code and iOS build number: up by one for every upload

        // LevelPlay (ads): Knot Loose's own apps. Empty = ads stay off on that platform.
        public const string LevelPlayAppKey = "29ecd9ccd";   // LevelPlay dashboard > Apps > Knot Loose (Android)
        public const string LevelPlayIosAppKey = "";
        // LevelPlay dashboard > Ad units > Knot Loose (Android). Empty = that format is disabled.
        public const string RewardedAdUnitId = "3zisdvn7kjyfkxtc";
        public const string InterstitialAdUnitId = "dddweviqyic5rhhi";
        public const string IosRewardedAdUnitId = "", IosInterstitialAdUnitId = "";
        // GameAnalytics (gameanalytics.com > Knot Loose > game settings > Setup). Empty = analytics only logs to the console.
        public const string GameAnalyticsGameKey = "9593ae4ec00114b2bb780d339eeea8ce";                 // Android
        public const string GameAnalyticsSecretKey = "af91d04cf5b37d6aa3feba0157d429951c2e967e";
        public const string GameAnalyticsIosGameKey = "", GameAnalyticsIosSecretKey = "";
        public const string AppleTeamId = "";
        public const string IosMinimumVersion = "15.0";

        private const string GameAnalyticsSettingsPath = "Assets/Resources/GameAnalytics/Settings.asset";
        private const string Root = "Assets/_Game";
        public const string ScenePath = Root + "/Scenes/Main.unity";
        public const string LogoPath = Root + "/Branding/EQB_Games_Logo.png";
        public const string GameLogoPath = Root + "/Branding/KnotLoose_Logo.png";
        /// <summary>The two logos on 2:1 canvases for the boot splash, which crops a taller logo (Tools/make_branding.py splash).</summary>
        public const string SplashLogoPath = Root + "/Branding/EQB_Games_Splash.png";
        public const string SplashGameLogoPath = Root + "/Branding/KnotLoose_Splash.png";
        public const string GameIconPath = Root + "/Branding/KnotLoose_Icon.png";
        public const string GameIconRoundPath = Root + "/Branding/KnotLoose_Icon_Round.png";
        public const string GameIconAdaptiveBgPath = Root + "/Branding/KnotLoose_Icon_Adaptive_BG.png";
        public const string GameIconAdaptiveFgPath = Root + "/Branding/KnotLoose_Icon_Adaptive_FG.png";
        public const string TvBannerPath = Root + "/Branding/TV_Banner.png";

        [MenuItem("KnotLoose/Setup Project")]
        public static void Run()
        {
            foreach (var dir in new[] { "Scenes", "Branding" }) Directory.CreateDirectory(Path.Combine(Root, dir));
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) Object.DestroyImmediate(light.gameObject);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Art.SkyBottom;
                cam.transform.position = new Vector3(4.5f, 5.5f, -10f);
            }
            var game = new GameObject("Game");
            game.AddComponent<GameBootstrap>();
            var ads = game.AddComponent<LevelPlayInitializer>();
            var adsSo = new SerializedObject(ads);
            adsSo.FindProperty("appKey").stringValue = LevelPlayAppKey;
            adsSo.FindProperty("iosAppKey").stringValue = LevelPlayIosAppKey;
            adsSo.ApplyModifiedPropertiesWithoutUndo();
            game.AddComponent<AdManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ApplyAdKeys();

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = BuildNumber;

            ConfigureSplash();
            ConfigureMobileRendering();
            ConfigureGameAnalytics();
            ConfigureBigScreensAndTv();
            ConfigureIos();
            ConfigureNotifications();

            AssetDatabase.SaveAssets();
            Debug.Log($"[KnotLoose] Project setup complete: scene {ScenePath}, bundle id {BundleId}, {Version} ({BuildNumber}).");
        }

        /// <summary>Boot splash: the EQB Games logo, then the game's logo, on the ink background; and the app icon (when the art exists).</summary>
        private const string NotificationSmallIconPath = "Assets/_Game/Branding/Notification_Small.png";
        private const string NotificationLargeIconPath = "Assets/_Game/Branding/Notification_Large.png";

        /// <summary>
        /// Mobile Notifications settings for Android: inexact scheduling (no exact-alarm permission, which Play restricts),
        /// reminders restored after a phone restart, and the status-bar / large icons (Tools/make_notification_icons.py).
        /// </summary>
        [MenuItem("KnotLoose/Configure Notifications")]
        public static void ConfigureNotifications()
        {
            Unity.Notifications.NotificationSettings.AndroidSettings.ExactSchedulingOption = 0;
            Unity.Notifications.NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
            Unity.Notifications.NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = false;   // we ask in context, not at launch
            Unity.Notifications.NotificationSettings.AndroidSettings.ClearDrawableResources();
            foreach (var (path, id, type) in new[]
                     {
                         (NotificationSmallIconPath, Notifications.SmallIcon, Unity.Notifications.NotificationIconType.Small),
                         (NotificationLargeIconPath, Notifications.LargeIcon, Unity.Notifications.NotificationIconType.Large),
                     })
            {
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    bool dirty = !ti.isReadable || ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed ||
                                 ti.textureType != TextureImporterType.Default || !ti.alphaIsTransparency;
                    if (dirty)
                    {
                        ti.textureType = TextureImporterType.Default;
                        ti.isReadable = true;
                        ti.mipmapEnabled = false;
                        ti.alphaIsTransparency = true;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        ti.SaveAndReimport();
                    }
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) { Debug.LogWarning($"[KnotLoose] Notification icon not found at {path}."); continue; }
                Unity.Notifications.NotificationSettings.AndroidSettings.AddDrawableResource(id, tex, type);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[KnotLoose] Notifications: inexact scheduling, reschedule on restart, icons " + Notifications.SmallIcon + "/" + Notifications.LargeIcon + ".");
        }

        [MenuItem("KnotLoose/Configure Splash and Icon")]
        public static void ConfigureSplash()
        {
            var logos = new System.Collections.Generic.List<PlayerSettings.SplashScreenLogo>();
            foreach (var (path, seconds) in new[] { (SplashLogoPath, 2.0f), (SplashGameLogoPath, 2.5f) })
            {
                var sprite = ImportSprite(path);
                if (sprite != null) logos.Add(PlayerSettings.SplashScreenLogo.Create(seconds, sprite));
            }
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = Art.Ink;
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
            PlayerSettings.SplashScreen.logos = logos.ToArray();

            var icon = ImportIcon(GameIconPath);
            if (icon != null)
            {
                // The square icon is the default (iOS, store, and any size not set below).
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                ConfigureAndroidIcons(icon);
            }
            Debug.Log($"[KnotLoose] Splash: {logos.Count} logo(s); app icon {(icon != null ? "set" : "not made yet")}.");
        }

        /// <summary>
        /// Android launcher icons from Tools/make_branding.py: adaptive (background + foreground layers, Android 8+),
        /// round (Android 7.1) and legacy (older). Without the adaptive layers, Android 8+ launchers shrink the square icon
        /// onto a white plate.
        /// </summary>
        private static void ConfigureAndroidIcons(Texture2D square)
        {
            var round = ImportIcon(GameIconRoundPath);
            var bg = ImportIcon(GameIconAdaptiveBgPath);
            var fg = ImportIcon(GameIconAdaptiveFgPath);
            var target = NamedBuildTarget.Android;
            void Apply(PlatformIconKind kind, params Texture2D[] layers)
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var i in icons) i.SetTextures(layers);
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
            if (bg != null && fg != null) Apply(UnityEditor.Android.AndroidPlatformIconKind.Adaptive, bg, fg);
            Apply(UnityEditor.Android.AndroidPlatformIconKind.Round, round != null ? round : square);
            Apply(UnityEditor.Android.AndroidPlatformIconKind.Legacy, square);
        }

        private static Texture2D ImportIcon(string path)
        {
            if (!File.Exists(path)) return null;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = importer.DoesSourceTextureHaveAlpha();
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite ImportSprite(string path)
        {
            if (!File.Exists(path)) return null;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>GameAnalytics settings: Android and iOS platforms, with keys once they are filled in above.</summary>
        [MenuItem("KnotLoose/Configure GameAnalytics")]
        public static void ConfigureGameAnalytics()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GameAnalyticsSDK.Setup.Settings>(GameAnalyticsSettingsPath);
            if (settings == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(GameAnalyticsSettingsPath));
                settings = ScriptableObject.CreateInstance<GameAnalyticsSDK.Setup.Settings>();
                AssetDatabase.CreateAsset(settings, GameAnalyticsSettingsPath);
            }
            foreach (var (platform, game, secret) in new[]
                     {
                         (RuntimePlatform.Android, GameAnalyticsGameKey, GameAnalyticsSecretKey),
                         (RuntimePlatform.IPhonePlayer, GameAnalyticsIosGameKey, GameAnalyticsIosSecretKey),
                     })
            {
                if (!settings.Platforms.Contains(platform)) settings.AddPlatform(platform);
                int i = settings.Platforms.IndexOf(platform);
                settings.UpdateGameKey(i, game);
                settings.UpdateSecretKey(i, secret);
            }
            settings.ResourceCurrencies = new System.Collections.Generic.List<string> { "coins" };
            settings.ResourceItemTypes = new System.Collections.Generic.List<string> { "reward", "purchase", "booster", "second_chance", "rope_style", "outfit" };
            // Custom dimensions every report can be split by (Analytics.UpdateDimensions): device kind and Premium.
            settings.CustomDimensions01 = new System.Collections.Generic.List<string>(Analytics.DeviceDimension);
            settings.CustomDimensions02 = new System.Collections.Generic.List<string>(Analytics.PremiumDimension);
            settings.CustomDimensions03 = new System.Collections.Generic.List<string>();
            EditorUtility.SetDirty(settings);
            Debug.Log($"[KnotLoose] GameAnalytics: {(string.IsNullOrEmpty(GameAnalyticsGameKey) ? "no keys yet, console only" : "configured")}.");
        }

        /// <summary>
        /// iOS: iPhone and iPad, iOS 15+, arm64, automatic signing. iPhones are held to portrait (ScreenInfo, and
        /// IosPostProcess allows only portrait in the iPhone's Info.plist); iPads turn freely, and their windows may be
        /// resized (UIRequiresFullScreen off). The build number follows the Android version code.
        /// </summary>
        [MenuItem("KnotLoose/Configure iOS")]
        public static void ConfigureIos()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.targetOSVersionString = IosMinimumVersion;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1);
            PlayerSettings.iOS.buildNumber = PlayerSettings.Android.bundleVersionCode.ToString();
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            if (!string.IsNullOrEmpty(AppleTeamId)) PlayerSettings.iOS.appleDeveloperTeamID = AppleTeamId;
            PlayerSettings.iOS.requiresFullScreen = false;
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            AssetDatabase.SaveAssets();
            Debug.Log($"[KnotLoose] iOS: {BundleId} {PlayerSettings.bundleVersion} ({PlayerSettings.iOS.buildNumber}), iPhone and iPad, iOS {IosMinimumVersion}+.");
        }

        /// <summary>
        /// Every Android screen: the manifest allows every orientation (phones are locked to portrait at runtime by
        /// ScreenInfo), Android TV listing, ARMv7 + ARM64, OpenGL ES 3 before Vulkan (budget TV drivers), as in Dockside.
        /// </summary>
        public static void ConfigureBigScreensAndTv()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
            PlayerSettings.Android.androidTVCompatibility = true;
            var banner = AssetDatabase.LoadAssetAtPath<Texture2D>(TvBannerPath);
            if (banner == null) Debug.LogWarning($"[KnotLoose] TV banner not made yet ({TvBannerPath}): needed before a TV build.");
            else
            {
                var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
                var so = new SerializedObject(settings);
                var enable = so.FindProperty("androidEnableBanner");
                if (enable != null) enable.boolValue = true;
                var banners = so.FindProperty("m_AndroidBanners");
                if (banners != null && banners.arraySize > 0)
                {
                    banners.GetArrayElementAtIndex(0).FindPropertyRelative("banner").objectReferenceValue = banner;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Writes the LevelPlay app keys and ad unit IDs (both platforms) into the Main scene's Game object.</summary>
        [MenuItem("KnotLoose/Apply Ad Keys")]
        public static void ApplyAdKeys()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var init = Object.FindFirstObjectByType<LevelPlayInitializer>();
            var ads = Object.FindFirstObjectByType<AdManager>();
            if (init == null || ads == null) { Debug.LogError("[KnotLoose] Main scene has no LevelPlayInitializer/AdManager."); return; }
            var so = new SerializedObject(init);
            so.FindProperty("appKey").stringValue = LevelPlayAppKey;
            so.FindProperty("iosAppKey").stringValue = LevelPlayIosAppKey;
            so.ApplyModifiedPropertiesWithoutUndo();
            var am = new SerializedObject(ads);
            am.FindProperty("rewardedAdUnitId").stringValue = RewardedAdUnitId;
            am.FindProperty("interstitialAdUnitId").stringValue = InterstitialAdUnitId;
            am.FindProperty("iosRewardedAdUnitId").stringValue = IosRewardedAdUnitId;
            am.FindProperty("iosInterstitialAdUnitId").stringValue = IosInterstitialAdUnitId;
            am.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[KnotLoose] Ad keys applied: Android {(string.IsNullOrEmpty(LevelPlayAppKey) ? "off" : "on")}, iOS {(string.IsNullOrEmpty(LevelPlayIosAppKey) ? "off" : "on")}.");
        }

        /// <summary>Full-resolution rendering and 4x MSAA on phones.</summary>
        [MenuItem("KnotLoose/Configure Mobile Rendering")]
        public static void ConfigureMobileRendering()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (asset == null) return;
            asset.renderScale = 1f;
            asset.msaaSampleCount = 4;
            EditorUtility.SetDirty(asset);
        }

        /// <summary>Generates levels 1..N and saves them as JSON under Resources/Levels (KnotLoose > Bake Levels).</summary>
        [MenuItem("KnotLoose/Bake Levels (1-40, Prototype A)")]
        public static void BakePrototypeLevels() => BakeLevels(40);

        public static void BakeLevels(int count)
        {
            var dir = Path.Combine(Root, "Resources", LevelRepository.Folder);
            Directory.CreateDirectory(dir);
            for (int n = 1; n <= count; n++)
            {
                var level = Curriculum.Build(n);
                File.WriteAllText(Path.Combine(dir, LevelRepository.FileName(n) + ".json"), JsonUtility.ToJson(level, true));
                var board = new Board(level);
                var solve = Solver.Solve(board);
                Debug.Log($"[KnotLoose] Baked level {n}: {level.width}x{level.height}, {level.ropes.Count} ropes, {level.crossings.Count} crossings, " +
                          $"{level.PegCount} pegs, mean free {solve.MeanFree:0.0}, casual win rate {Solver.CasualWinRate(board, 400, 7):0.00} " +
                          $"(target {Curriculum.TargetWinRate(n):0.00}){(level.hard ? ", hard" : "")}{(level.knot >= 0 ? $", knot {level.knot}" : "")}");
            }
            AssetDatabase.Refresh();
        }
    }
}
