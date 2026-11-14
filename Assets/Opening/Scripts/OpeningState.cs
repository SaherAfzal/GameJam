using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Where the opening is right now.</summary>
public enum OpeningFlow { Title, Walk, Call, Pull, Done }

/// <summary>
/// Shared state between the Opening scene and the main game. Existing scripts are NOT changed:
///  - Finished: true once the opening has played (the main scene can read it if it ever needs to).
///  - Volumes chosen in SETTINGS are saved in PlayerPrefs and, when the main scene loads,
///    copied into the existing AudioManager's public musicVolume / sfxVolume fields.
///    (Only if the player actually changed them - otherwise nothing is touched.)
/// </summary>
public static class OpeningState
{
    public static bool Finished;
    public static bool EndedWithFlash;      // the pull ended on a white flash (TokGreeting fades from white)
    private static bool greeted;
    public static OpeningFlow Flow = OpeningFlow.Title;

    public const string MusicKey = "popout_music", SfxKey = "popout_sfx";
    public static float MusicVolume => PlayerPrefs.GetFloat(MusicKey, 0.8f);
    public static float SfxVolume => PlayerPrefs.GetFloat(SfxKey, 0.8f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // First time the game loads after the opening: Tok says hello (runtime only, nothing saved in the scene).
        if (Finished && !greeted && scene.name != "Opening")
        {
            greeted = true;
            var g = new GameObject("TokGreeting");
            SceneManager.MoveGameObjectToScene(g, scene);        // make sure it lives in the game scene
            g.AddComponent<TokGreeting>();
        }

        var am = AudioManager.Instance;
        if (am == null) return;
        if (PlayerPrefs.HasKey(MusicKey)) am.musicVolume = MusicVolume;
        if (PlayerPrefs.HasKey(SfxKey)) am.sfxVolume = SfxVolume;
    }
}
