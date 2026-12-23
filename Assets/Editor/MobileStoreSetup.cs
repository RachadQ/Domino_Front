using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using System.IO;
using UnityEditor.iOS.Xcode;
#endif

public static class MobileStoreSetup
{
    public const string DefaultBundleId = "com.tundastudios.dominoscutthroat";
    public const string AppIconPath = "Assets/Art/AppIcon.png";
    public const string MainScenePath = "Assets/Scenes/DominoTableScene.unity";

    static Texture2D LoadConfiguredAppIcon()
    {
        var importer = AssetImporter.GetAtPath(AppIconPath) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.alphaSource != TextureImporterAlphaSource.None) { importer.alphaSource = TextureImporterAlphaSource.None; changed = true; }
            if (importer.maxTextureSize < 1024) { importer.maxTextureSize = 1024; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (changed) importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
    }

    static void ApplyIconKind(NamedBuildTarget target, IconKind kind, Texture2D icon)
    {
        var sizes = PlayerSettings.GetIconSizes(target, kind);
        if (sizes == null || sizes.Length == 0) return;
        var icons = new Texture2D[sizes.Length];
        for (int i = 0; i < icons.Length; i++) icons[i] = icon;
        PlayerSettings.SetIcons(target, icons, kind);
    }

    static void AssignAppIcons(Texture2D icon)
    {
        if (icon == null) return;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        ApplyIconKind(NamedBuildTarget.Android, IconKind.Any, icon);
        ApplyIconKind(NamedBuildTarget.iOS, IconKind.Application, icon);
        ApplyIconKind(NamedBuildTarget.iOS, IconKind.Settings, icon);
        ApplyIconKind(NamedBuildTarget.iOS, IconKind.Notification, icon);
        ApplyIconKind(NamedBuildTarget.iOS, IconKind.Spotlight, icon);
        ApplyIconKind(NamedBuildTarget.iOS, IconKind.Store, icon);
    }

    static bool HasAssignedIcons(NamedBuildTarget target, IconKind kind)
    {
        var icons = PlayerSettings.GetIcons(target, kind);
        return icons != null && icons.Any(t => t != null);
    }

    static void EnsureBuildScenes()
    {
        if (!AssetDatabase.AssetPathExists(MainScenePath))
        {
            Debug.LogError("[Dominos Store Setup] Main scene missing at " + MainScenePath);
            return;
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
    }

    [MenuItem("Tools/Dominos/Configure Mobile Store Settings")]
    public static void ConfigureMobileStoreSettings()
    {
        EnsureBuildScenes();
        PlayerSettings.companyName = "Tunda Studios";
        PlayerSettings.productName = "Dominos Cut-Throat";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, DefaultBundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, DefaultBundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, DefaultBundleId);

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        EditorUserBuildSettings.buildAppBundle = true;

        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;

        var icon = LoadConfiguredAppIcon();
        if (icon != null)
        {
            AssignAppIcons(icon);
            Debug.Log("[Dominos Store Setup] Assigned 2D app icon from " + AppIconPath + " to Default, Android, and iOS slots.");
        }
        else
        {
            Debug.LogWarning("[Dominos Store Setup] App icon not found at " + AppIconPath);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Dominos Store Setup] Configured Build Scenes (" + MainScenePath + "), Bundle ID (" + DefaultBundleId + "), Android IL2CPP/ARM64/AAB, iOS 15+, and HTTPS-only policy.");
        CheckStoreReadiness();
    }

    [MenuItem("Tools/Dominos/Check Mobile Store Readiness")]
    public static void CheckStoreReadiness()
    {
        var issues = new List<string>();
        var scenes = EditorBuildSettings.scenes;
        if (scenes == null || !scenes.Any(s => s.enabled && s.path == MainScenePath))
            issues.Add("Main scene " + MainScenePath + " is missing or disabled in Build Settings.");
        string androidId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        string iosId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);
        if (string.IsNullOrEmpty(androidId) || androidId.Contains("DefaultCompany"))
            issues.Add("Android Application Identifier is unset or DefaultCompany.");
        if (string.IsNullOrEmpty(iosId) || iosId.Contains("DefaultCompany"))
            issues.Add("iOS Bundle Identifier is unset or DefaultCompany.");
        if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            issues.Add("Android Scripting Backend must be IL2CPP for 64-bit Google Play submission.");
        if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            issues.Add("Android ARM64 architecture must be enabled for Google Play.");
        if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            issues.Add("Android release Keystore is not configured.");
        if (string.IsNullOrEmpty(PlayerSettings.iOS.appleDeveloperTeamID))
            issues.Add("Apple Developer Team ID is not set.");
        bool hasDefaultIcon = HasAssignedIcons(NamedBuildTarget.Unknown, IconKind.Any);
        if (!hasDefaultIcon && !HasAssignedIcons(NamedBuildTarget.Android, IconKind.Any))
            issues.Add("Android app icons are not assigned. Run Tools -> Dominos -> Configure Mobile Store Settings.");
        if (!hasDefaultIcon && !HasAssignedIcons(NamedBuildTarget.iOS, IconKind.Application))
            issues.Add("iOS app icons (including 1024x1024 App Store icon) are not assigned. Run Tools -> Dominos -> Configure Mobile Store Settings.");
        var api = Object.FindAnyObjectByType<ApiClient>();
        if (api != null && !api.BaseUrl.StartsWith("https://"))
            issues.Add("DominoTableScene ApiClient.baseUrl is '" + api.BaseUrl + "' — change to your public https:// server before building for mobile.");

        if (issues.Count == 0)
            Debug.Log("[Dominos Store Readiness] PASS: All automated mobile store checks passed!");
        else
            Debug.LogWarning("[Dominos Store Readiness] " + issues.Count + " item(s) remaining:\n- " + string.Join("\n- ", issues));
    }

#if UNITY_IOS
    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.iOS) return;
        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        plist.WriteToFile(plistPath);
    }
#endif
}
