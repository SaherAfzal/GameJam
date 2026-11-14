using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor only: pressing Play always starts the game from the Opening scene (title + story),
/// no matter which scene is open - just like the real build does.
/// Toggle with the menu  POP OUT / Opening / Play From Opening.
/// </summary>
[InitializeOnLoad]
public static class PlayFromOpening
{
    const string Key = "PopOut_PlayFromOpening";
    const string Menu = "POP OUT/Opening/Play From Opening";
    const string ScenePath = "Assets/Opening/Opening.unity";

    static PlayFromOpening() => EditorApplication.delayCall += Apply;

    static bool On => EditorPrefs.GetBool(Key, true);

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = On ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) : null;
        Menu_Check();
    }

    [MenuItem(Menu)]
    static void Toggle()
    {
        EditorPrefs.SetBool(Key, !On);
        Apply();
    }

    static void Menu_Check() => UnityEditor.Menu.SetChecked(Menu, On);
}
