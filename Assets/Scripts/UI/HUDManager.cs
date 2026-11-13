using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDManager : MonoBehaviour
{
    [Header("Fragment Counter")]
    public TextMeshProUGUI fragmentText;

    [Header("World Indicator")]
    public TextMeshProUGUI worldLabel;
    public Image worldIndicatorBg;
    public Color realWorldColor = new Color(0.1f, 0.1f, 0.15f, 0.8f);
    public Color pixelWorldColor = new Color(0.05f, 0.4f, 0.05f, 0.8f);

    [Header("Key Indicator")]
    public GameObject keyIcon;

    [Header("Switch Prompt")]
    public TextMeshProUGUI switchPrompt;

    void OnEnable()
    {
        GameManager.Instance.OnFragmentCollected += UpdateFragments;
        WorldSwitchManager.Instance.OnWorldChanged += UpdateWorldUI;
        UpdateFragments(0);
        UpdateWorldUI(World.Real);
    }

    void OnDisable()
    {
        if (GameManager.Instance)
            GameManager.Instance.OnFragmentCollected -= UpdateFragments;
        if (WorldSwitchManager.Instance)
            WorldSwitchManager.Instance.OnWorldChanged -= UpdateWorldUI;
    }

    void Update()
    {
        if (keyIcon)
            keyIcon.SetActive(KeyItem.HasKey);
    }

    void UpdateFragments(int count)
    {
        if (fragmentText)
            fragmentText.text = $"Fragments: {count} / {GameManager.Instance.totalFragments}";
    }

    void UpdateWorldUI(World world)
    {
        bool isPixel = world == World.Pixel;

        if (worldLabel)
            worldLabel.text = isPixel ? "PIXEL WORLD" : "REAL WORLD";

        if (worldIndicatorBg)
            worldIndicatorBg.color = isPixel ? pixelWorldColor : realWorldColor;

        if (switchPrompt)
            switchPrompt.text = WorldSwitchManager.Instance.IsSwitching ? "" : "[Q] Switch World";
    }
}
