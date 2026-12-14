using System.IO;
using UnityEditor;
using UnityEngine;

static class OptionsKitMenuItems
{
    const string ConfigPath = "Assets/Resources/OptionsKitConfig.asset";

    [MenuItem("Tools/Options Kit/Create Config")]
    static void CreateConfig()
    {
        var existing = AssetDatabase.LoadAssetAtPath<OptionsKitConfig>(ConfigPath);
        if (existing == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            existing = ScriptableObject.CreateInstance<OptionsKitConfig>();
            AssetDatabase.CreateAsset(existing, ConfigPath);
            AssetDatabase.SaveAssets();
        }
        Selection.activeObject = existing;
        EditorGUIUtility.PingObject(existing);
    }

    [MenuItem("Tools/Options Kit/Open Menu")]
    static void OpenMenu()
    {
        OptionsKit.Open();
    }

    [MenuItem("Tools/Options Kit/Open Menu", true)]
    static bool CanOpenMenu()
    {
        return Application.isPlaying && !OptionsKit.IsOpen;
    }

    [MenuItem("Tools/Options Kit/Delete Saved Options")]
    static void DeleteSaved()
    {
        if (!EditorUtility.DisplayDialog("Options Kit", "Delete every option saved in PlayerPrefs for this project, including rebinds?", "Delete", "Cancel")) return;
        foreach (var setting in OptionsKit.Settings) PlayerPrefs.DeleteKey(OptionsKitSetting.PrefsPrefix + setting.key);
        PlayerPrefs.DeleteKey(OptionsKitSetting.PrefsPrefix + "bindings");
        PlayerPrefs.Save();
    }
}
