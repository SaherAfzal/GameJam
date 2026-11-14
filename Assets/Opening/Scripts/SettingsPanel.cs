using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// SETTINGS: Music and SFX volume sliders + BACK.
/// Values are saved (PlayerPrefs) and applied to the existing game's AudioManager when it loads
/// (see OpeningState). The title music reacts live to the Music slider.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    public CanvasGroup group;
    public Slider musicSlider, sfxSlider;
    public Button backButton;
    public AudioSource music;           // opening music, previewed live
    public AudioSource sfxPreview;      // plays a blip so you hear the SFX level
    public TitleScreen title;

    public bool IsOpen { get; private set; }

    void Start()
    {
        musicSlider.value = OpeningState.MusicVolume;
        sfxSlider.value = OpeningState.SfxVolume;
        musicSlider.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat(OpeningState.MusicKey, v); if (music) music.volume = v; });
        sfxSlider.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat(OpeningState.SfxKey, v); if (sfxPreview) { sfxPreview.volume = v; sfxPreview.Play(); } });
        backButton.onClick.AddListener(Close);
        if (music) music.volume = OpeningState.MusicVolume;
        Show(false);
    }

    public void Open()
    {
        Show(true);
        EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
    }

    public void Close()
    {
        PlayerPrefs.Save();
        Show(false);
        title.BackFromSettings();
    }

    void Show(bool on)
    {
        IsOpen = on;
        group.alpha = on ? 1f : 0f;
        group.interactable = group.blocksRaycasts = on;
    }
}
