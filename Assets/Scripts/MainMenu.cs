using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The title screen. Builds itself in code (like the screens in Scripts/Polish):
//   - "NOIR 1952" in the middle, with the skyscraper standing behind it
//   - PLAY            -> Tutorial
//   - LEVEL SELECT    -> Tutorial / Level 1-4 / Back
// Put this on one object in the MainMenu scene and assign the sprite and font in the Inspector.
public class MainMenu : MonoBehaviour
{
    [Tooltip("Drawn behind the title.")]
    [SerializeField] Sprite skyscraper;

    [Tooltip("Font for the title and buttons. Swap in any TMP font asset (an Art Deco one looks best).")]
    [SerializeField] TMP_FontAsset font;

    // Button label -> scene name. Scenes must be in File > Build Profiles > Scene List.
    static readonly (string label, string scene)[] Levels =
    {
        ("Tutorial", "Tutorial"),
        ("Level 1", "Level_1"),
        ("Level 2", "Level_1_5"),
        ("Level 3", "Level_2"),
        ("Level 4", "Level_3"),
    };

    const float PanelFadeSeconds = 0.25f;

    // Music: Assets/Resources/Audio/MainMenu_Jazz.ogg, looping for as long as the menu is up.
    const string MusicClip = "Audio/MainMenu_Jazz";
    const float MusicVolume = 0.5f;
    const float MusicFadeInSeconds = 2.5f;
    const float MusicFadeOutSeconds = 0.6f; // matches SceneFader's fade to black

    // Hover: a faint tick and a gentle grow.
    const string HoverClip = "Audio/UIHover";
    const float HoverVolume = 0.25f;
    const float HoverScale = 1.08f;
    const float HoverSeconds = 0.18f;

    const string ClickClip = "Audio/UIClick";
    const float ClickVolume = 0.6f;

    static readonly Color Night = new Color(0.035f, 0.035f, 0.045f);
    static readonly Color Gold = new Color(0.83f, 0.69f, 0.42f);

    CanvasGroup mainButtons;
    CanvasGroup levelButtons;
    Coroutine switchRoutine;
    AudioSource music;
    Coroutine musicFade;
    AudioSource sfx;
    AudioClip hoverSound;
    AudioClip clickSound;

    void Awake()
    {
        Time.timeScale = 1f;

        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
        }

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        SetUpAudio();
        UIBuild.OverlayCanvas(gameObject, 10, clickable: true);
        BuildBackground();
        BuildTitle();
        mainButtons = BuildMainButtons();
        levelButtons = BuildLevelButtons();
        Show(mainButtons, true);
        Show(levelButtons, false);
    }

    // ---------------------------------------------------------------- layout

    void BuildBackground()
    {
        UIBuild.Stretch(UIBuild.Panel("Night", transform, Night, raycast: false));

        if (skyscraper != null)
        {
            var building = UIBuild.Panel("Skyscraper", transform, new Color(0.42f, 0.42f, 0.47f), raycast: false);
            var image = building.GetComponent<Image>();
            image.sprite = skyscraper;
            image.preserveAspect = true;
            // Rises from the bottom of the screen up past the title.
            building.anchorMin = building.anchorMax = new Vector2(0.5f, 0f);
            building.pivot = new Vector2(0.5f, 0f);
            building.anchoredPosition = new Vector2(0f, -40f);
            building.sizeDelta = new Vector2(480f, 1080f);
        }

        // Darkens the bottom so the buttons stay readable over the building.
        var shade = UIBuild.Panel("Shade", transform, new Color(0f, 0f, 0f, 0.55f), raycast: false);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = new Vector2(1f, 0.42f);
        shade.offsetMin = shade.offsetMax = Vector2.zero;
    }

    void BuildTitle()
    {
        var root = new GameObject("Title", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        UIBuild.Place(root, new Vector2(0f, 90f), new Vector2(1400f, 260f));

        // Backing plate so the title reads cleanly against the building.
        var plate = UIBuild.Panel("Plate", root, new Color(0f, 0f, 0f, 0.6f), raycast: false);
        UIBuild.Place(plate, Vector2.zero, new Vector2(980f, 230f));
        UIBuild.Border(plate, Gold, 3f);
        var inner = UIBuild.Panel("Inner", plate, new Color(0, 0, 0, 0), raycast: false);
        UIBuild.Stretch(inner);
        inner.offsetMin = new Vector2(12f, 12f);
        inner.offsetMax = new Vector2(-12f, -12f);
        UIBuild.Border(inner, new Color(Gold.r, Gold.g, Gold.b, 0.5f), 1.5f);

        var shadow = MakeText("Shadow", root, "NOIR 1952", 150f, new Color(0f, 0f, 0f, 0.85f));
        shadow.characterSpacing = 18f;
        UIBuild.Stretch(shadow.rectTransform);
        shadow.rectTransform.anchoredPosition = new Vector2(6f, -6f);

        var title = MakeText("Text", root, "NOIR 1952", 150f, UIBuild.Paper);
        title.characterSpacing = 18f;
        UIBuild.Stretch(title.rectTransform);
    }

    CanvasGroup BuildMainButtons()
    {
        var group = ButtonGroup("MainButtons");
        Button(group.transform, "Play", new Vector2(0f, -150f), () => Load("Tutorial"));
        Button(group.transform, "Level Select", new Vector2(0f, -250f), () => SwitchTo(levelButtons, mainButtons));
        return group;
    }

    CanvasGroup BuildLevelButtons()
    {
        var group = ButtonGroup("LevelButtons");

        // Row of three, then a row of two, then Back.
        Vector2[] spots =
        {
            new Vector2(-350f, -150f), new Vector2(0f, -150f), new Vector2(350f, -150f),
            new Vector2(-175f, -250f), new Vector2(175f, -250f),
        };
        for (int i = 0; i < Levels.Length; i++)
        {
            string scene = Levels[i].scene;
            Button(group.transform, Levels[i].label, spots[i], () => Load(scene));
        }
        Button(group.transform, "Back", new Vector2(0f, -370f), () => SwitchTo(mainButtons, levelButtons), small: true);
        return group;
    }

    // ---------------------------------------------------------------- audio

    void SetUpAudio()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>(MusicClip);
        music.loop = true;
        music.playOnAwake = false;
        music.volume = 0f;
        if (music.clip != null)
        {
            music.Play();
            FadeMusicTo(MusicVolume, MusicFadeInSeconds);
        }
        else Debug.LogWarning("MainMenu: couldn't find Resources/" + MusicClip);

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        hoverSound = Resources.Load<AudioClip>(HoverClip);
        clickSound = Resources.Load<AudioClip>(ClickClip);
    }

    void FadeMusicTo(float target, float seconds)
    {
        if (musicFade != null) StopCoroutine(musicFade);
        musicFade = StartCoroutine(FadeMusic(target, seconds));
    }

    IEnumerator FadeMusic(float target, float seconds)
    {
        float start = music.volume;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            music.volume = Mathf.Lerp(start, target, t);
            yield return null;
        }
        music.volume = target;
    }

    void PlayHover()
    {
        if (hoverSound == null) return;
        sfx.pitch = Random.Range(0.97f, 1.03f); // tiny variation so repeated hovers don't sound robotic
        sfx.PlayOneShot(hoverSound, HoverVolume);
    }

    void PlayClick()
    {
        if (clickSound == null) return;
        sfx.pitch = 1f;
        sfx.PlayOneShot(clickSound, ClickVolume);
    }

    // ---------------------------------------------------------------- behaviour

    void Load(string scene)
    {
        mainButtons.interactable = levelButtons.interactable = false; // no double clicks during the fade
        mainButtons.blocksRaycasts = levelButtons.blocksRaycasts = false;
        FadeMusicTo(0f, MusicFadeOutSeconds);
        SceneFader.LoadScene(scene);
    }

    void SwitchTo(CanvasGroup show, CanvasGroup hide)
    {
        if (switchRoutine != null) StopCoroutine(switchRoutine);
        switchRoutine = StartCoroutine(SwitchRoutine(show, hide));
    }

    IEnumerator SwitchRoutine(CanvasGroup show, CanvasGroup hide)
    {
        hide.interactable = hide.blocksRaycasts = false;
        yield return UITween.Fade(hide, 0f, PanelFadeSeconds);
        yield return UITween.Fade(show, 1f, PanelFadeSeconds);
        show.interactable = show.blocksRaycasts = true;
    }

    static void Show(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = group.blocksRaycasts = visible;
    }

    // ---------------------------------------------------------------- helpers

    CanvasGroup ButtonGroup(string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        UIBuild.Stretch(rect);
        return rect.gameObject.AddComponent<CanvasGroup>();
    }

    TextMeshProUGUI MakeText(string name, Transform parent, string value, float size, Color color)
    {
        var text = UIBuild.Text(name, parent, value, size, color, FontStyles.Bold);
        if (font != null) text.font = font;
        return text;
    }

    void Button(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick, bool small = false)
    {
        var rect = UIBuild.Panel(label, parent, new Color(0f, 0f, 0f, 0.55f));
        UIBuild.Place(rect, position, small ? new Vector2(220f, 64f) : new Vector2(320f, 80f));
        UIBuild.Border(rect, Gold, 2f);

        var button = rect.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1.6f, 1.4f, 1f, 1f); // warms the fill on hover
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(PlayClick);
        button.onClick.AddListener(onClick);

        var hover = rect.gameObject.AddComponent<HoverGrow>();
        hover.Setup(HoverScale, HoverSeconds, PlayHover);

        var text = MakeText("Label", rect, label.ToUpper(), small ? 26f : 32f, UIBuild.Paper);
        text.characterSpacing = 6f;
        UIBuild.Stretch(text.rectTransform);
    }
}
