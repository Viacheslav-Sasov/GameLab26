using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal sealed class ClassroomGameScreens
{
    private static readonly Color32 Ink = new(30, 52, 92, 255);
    private static readonly Color32 Paper = new(255, 252, 233, 255);
    private static readonly Color32 Red = new(179, 55, 49, 255);
    private static bool restartIntoClassroom;

    private readonly Font font;
    private readonly int sceneIndex;
    private readonly ClassroomSession session;
    private GameObject overlay;
    private float? normalTimeScale;
    private bool startRequested;
    private bool reloading;

    internal bool OverlayVisible => overlay != null || reloading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearRestartRequest() => restartIntoClassroom = false;

    internal ClassroomGameScreens(Font font, int sceneIndex, ClassroomSession session)
    {
        this.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        this.sceneIndex = sceneIndex;
        this.session = session;
        if (!restartIntoClassroom) Show(false);
        restartIntoClassroom = false;
    }

    internal bool ShowVictoryIfComplete()
    {
        if (OverlayVisible || !session.AllReportsSubmitted) return false;
        Show(true);
        return true;
    }

    private void Show(bool victory)
    {
        overlay = new GameObject(victory ? "Victory" : "Main menu", typeof(RectTransform));
        overlay.SetActive(false);
        Canvas canvas = overlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = overlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        overlay.AddComponent<GraphicRaycaster>();

        Image shade = ComputerUI.Panel(overlay.transform, "Shade", Vector2.zero, Vector2.zero,
            new Color32(15, 19, 26, victory ? (byte)145 : (byte)74));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.raycastTarget = true;

        Button first = victory ? Victory() : Menu();
        // The classroom uses its own world-space input and has no EventSystem.
        EventSystem events = overlay.AddComponent<EventSystem>();
        events.firstSelectedGameObject = first.gameObject;
        overlay.AddComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
        normalTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        overlay.SetActive(true);
    }

    private RectTransform Sheet(float width, float height, float offset, float angle)
    {
        RectTransform page = ComputerUI.Rect(overlay.transform, "Notebook", Vector2.zero, new Vector2(width, height));
        page.anchorMin = page.anchorMax = page.pivot = new Vector2(.5f, .5f);
        page.anchoredPosition = new Vector2(offset, 0);
        page.localRotation = Quaternion.Euler(0, 0, angle);
        ComputerUI.Panel(page, "Shadow", new Vector2(5, 7), page.sizeDelta, new Color32(0, 0, 0, 80));
        ComputerUI.Panel(page, "Paper", Vector2.zero, page.sizeDelta, Paper);
        for (int y = 44; y < height; y += 24)
            ComputerUI.Panel(page, "Line", new Vector2(0, y), new Vector2(width, 1), new Color32(124, 165, 203, 95));
        ComputerUI.Panel(page, "Margin", new Vector2(38, 0), new Vector2(2, height), new Color32(212, 74, 71, 135));
        return page;
    }

    private Button Menu()
    {
        RectTransform page = Sheet(430, 380, -205, 2);
        Write(page, "5 лабораторок", 57, 38, 360, 58, 44, Ink, true);
        Write(page, "с Кислюк", 58, 88, 330, 55, 42, Ink, true);
        ComputerUI.Panel(page, "Underline", new Vector2(60, 144), new Vector2(194, 3), Red);
        Button play = ActionButton(page, "Начать игру", 58, 200, 306, () => startRequested = true);
        ActionButton(page, "Выйти", 58, 272, 306, Quit);
        return play;
    }

    private Button Victory()
    {
        RectTransform page = Sheet(590, 432, 0, 0);
        Write(page, "Победа!", 62, 24, 320, 64, 46, Red, true);
        Write(page, "Все пять лабораторных приняты.", 64, 94, 500, 42, 24, Ink);
        Metric(page, 153, "Отчёты", $"{session.SubmittedReports}/{ClassroomSession.LabCount}");
        Metric(page, 201, "Журналы", $"{session.VerifiedAttendanceLabs}/{ClassroomSession.LabCount}");
        Metric(page, 249, "Замечания", session.Reports.Count.ToString());
        Metric(page, 297, "Телефоны сданы", session.PhonesSurrendered.ToString());
        Button replay = ActionButton(page, "Сыграть ещё", 62, 350, 232, () => Reload(true));
        ActionButton(page, "В главное меню", 310, 350, 246, () => Reload(false));
        return replay;
    }

    private void Metric(Transform page, float y, string name, string value)
    {
        Write(page, name, 64, y, 350, 36, 21, Ink);
        Write(page, value, 443, y, 92, 36, 21, Ink, true).alignment = TextAnchor.MiddleRight;
    }

    private Button ActionButton(Transform page, string caption, float x, float y, float width, UnityAction action)
    {
        Vector2 size = new(width, 52);
        Image strip = ComputerUI.Panel(page, caption, new Vector2(x, y), size, Color.white);
        strip.raycastTarget = true;
        Button button = strip.gameObject.AddComponent<Button>();
        button.targetGraphic = strip;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color32(210, 226, 241, 210);
        colors.highlightedColor = new Color32(255, 235, 135, 255);
        colors.selectedColor = new Color32(255, 225, 106, 255);
        colors.pressedColor = new Color32(235, 181, 64, 255);
        colors.fadeDuration = .08f;
        button.colors = colors;
        button.onClick.AddListener(action);
        Write(strip.transform, caption, 0, 0, width, size.y, 22, Ink, true).alignment = TextAnchor.MiddleCenter;
        return button;
    }

    private Text Write(Transform parent, string value, float x, float y, float width, float height,
        int size, Color color, bool bold = false)
    {
        Text text = ComputerUI.Label(parent, font, value, new Vector2(x, y), new Vector2(width, height), size, color);
        text.alignment = TextAnchor.MiddleLeft;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = size;
        return text;
    }

    // Close after the UI module finishes dispatching the click or submit event.
    internal void Update()
    {
        if (!startRequested) return;
        startRequested = false;
        Close();
    }

    internal void Close()
    {
        Resume();
        if (overlay == null) return;
        overlay.SetActive(false);
        Object.Destroy(overlay);
        overlay = null;
    }

    private void Resume()
    {
        if (!normalTimeScale.HasValue) return;
        Time.timeScale = normalTimeScale.Value;
        normalTimeScale = null;
    }

    private void Reload(bool playImmediately)
    {
        if (reloading) return;
        reloading = true;
        restartIntoClassroom = playImmediately;
        Resume();
        SceneManager.LoadScene(sceneIndex);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
