using System.Collections.Generic;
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

    [MenuItem("Tools/Dominos/Configure Mobile Store Settings")]
    public static void ConfigureMobileStoreSettings()
    {
        PlayerSettings.companyName = "Tunda Studios";
        PlayerSettings.productName = "Dominos Cut-Throat";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, DefaultBundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, DefaultBundleId);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        EditorUserBuildSettings.buildAppBundle = true;
        AssetDatabase.SaveAssets();
        Debug.Log("[Dominos Store Setup] Applied Bundle ID (" + DefaultBundleId + "), Android IL2CPP, ARM64+ARMv7, and AAB build mode.");
        CheckStoreReadiness();
    }

    [MenuItem("Tools/Dominos/Check Mobile Store Readiness")]
    public static void CheckStoreReadiness()
    {
        var issues = new List<string>();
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
        if (PlayerSettings.GetIcons(NamedBuildTarget.Android, IconKind.Any).Length == 0)
            issues.Add("Android app icons are not assigned.");
        if (PlayerSettings.GetIcons(NamedBuildTarget.iOS, IconKind.Application).Length == 0)
            issues.Add("iOS app icons (including 1024x1024 App Store icon) are not assigned.");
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
