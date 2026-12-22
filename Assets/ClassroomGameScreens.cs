using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

internal sealed class ClassroomGameScreens
{
    private const float Width = 960f;
    private const float Height = 540f;
    private static readonly Rect MenuStart = new(66, 316, 220, 49);
    private static readonly Rect MenuExit = new(66, 375, 220, 43);
    private static readonly Rect VictoryReplay = new(58, 405, 260, 54);
    private static readonly Rect VictoryMenu = new(332, 405, 236, 54);
    private static readonly Color32 Ink = new(12, 24, 33, 255);
    private static readonly Color32 Panel = new(20, 36, 47, 255);
    private static readonly Color32 Raised = new(34, 55, 66, 255);
    private static readonly Color32 White = new(240, 247, 245, 255);
    private static readonly Color32 Muted = new(180, 201, 206, 255);
    private static readonly Color32 Mint = new(147, 228, 196, 255);
    private static bool restartIntoClassroom;

    private readonly Font font;
    private readonly int sceneIndex;
    private readonly ClassroomSession session;
    private readonly float normalTimeScale;
    private ScreenMode mode;
    private bool paused;
    private bool reloading;
    private GUIStyle eyebrowStyle, titleStyle, bodyStyle, buttonStyle, metricStyle;

    private enum ScreenMode { Menu, Classroom, Victory }
    internal bool OverlayVisible => mode != ScreenMode.Classroom || reloading;
    private Rect PrimaryButton => mode == ScreenMode.Victory ? VictoryReplay : MenuStart;
    private Rect SecondaryButton => mode == ScreenMode.Victory ? VictoryMenu : MenuExit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearRestartRequest() => restartIntoClassroom = false;

    internal ClassroomGameScreens(Font font, int sceneIndex, ClassroomSession session)
    {
        this.font = font;
        this.sceneIndex = sceneIndex;
        this.session = session;
        normalTimeScale = Time.timeScale;
        mode = restartIntoClassroom ? ScreenMode.Classroom : ScreenMode.Menu;
        restartIntoClassroom = false;
        if (mode == ScreenMode.Menu) Pause();
    }

    internal bool ShowVictoryIfComplete()
    {
        if (mode != ScreenMode.Classroom || !session.AllReportsSubmitted) return false;
        mode = ScreenMode.Victory;
        Pause();
        return true;
    }

    internal void HandleInput(Mouse mouse, Keyboard keyboard)
    {
        if (reloading || mode == ScreenMode.Classroom) return;
        Vector2 point = Pointer(mouse);
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool enter = keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
        if (enter || (click && PrimaryButton.Contains(point)))
        {
            if (mode == ScreenMode.Victory) Reload(true);
            else
            {
                mode = ScreenMode.Classroom;
                ReleasePause();
            }
        }
        else if (click && SecondaryButton.Contains(point))
        {
            if (mode == ScreenMode.Victory) Reload(false);
            else Quit();
        }
    }

    internal void Draw(Mouse mouse)
    {
        eyebrowStyle ??= Style(16, Mint, true);
        titleStyle ??= Style(56, White, true);
        bodyStyle ??= Style(22, Muted);
        buttonStyle ??= Style(20, Ink, true, TextAnchor.MiddleCenter);
        metricStyle ??= Style(24, White, true, TextAnchor.MiddleRight);

        bool victory = mode == ScreenMode.Victory;
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color32(9, 19, 27, victory ? (byte)195 : (byte)78));
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = previous * Matrix4x4.TRS(Offset, Quaternion.identity, new Vector3(Scale, Scale, 1));
        try
        {
            Vector2 point = Pointer(mouse);
            if (victory)
            {
                Fill(new Rect(0, 0, Width, Height), Panel);
                Fill(new Rect(0, 0, Width, 5), Mint);
                Fill(new Rect(652, 5, 308, 535), Raised);
                DrawVictory(point);
                GUI.Label(new Rect(58, 475, 510, 27), "Enter  ·  основное действие", eyebrowStyle);
            }
            else DrawMenu(point);
        }
        finally { GUI.matrix = previous; }
    }

    private void DrawMenu(Vector2 point)
    {
        Fill(new Rect(32, 108, 474, 342), new Color32(18, 26, 29, 232));
        GUI.Label(new Rect(62, 147, 414, 64), "5 лабораторок", titleStyle);
        GUI.Label(new Rect(62, 205, 414, 64), "с Кислюк", titleStyle);
        Button(PrimaryButton, "Начать игру", point, true);

        Rect exit = SecondaryButton;
        bool hovered = !reloading && exit.Contains(point);
        if (hovered) Fill(exit, Raised);
        buttonStyle.normal.textColor = hovered ? White : Muted;
        GUI.Label(exit, "Выйти", buttonStyle);
    }

    private void DrawVictory(Vector2 point)
    {
        GUI.Label(new Rect(58, 54, 550, 27), "ЗАНЯТИЕ ЗАВЕРШЕНО", eyebrowStyle);
        GUI.Label(new Rect(57, 119, 560, 83), "Победа!", titleStyle);
        GUI.Label(new Rect(58, 226, 554, 38), "Все пять лабораторных пройдены.", bodyStyle);
        GUI.Label(new Rect(58, 262, 554, 38), "Отчёты приняты. Можно выдохнуть.", bodyStyle);
        GUI.Label(new Rect(690, 71, 222, 29), "ИТОГИ ЗАНЯТИЯ", eyebrowStyle);
        Metric(119, "Отчёты", $"{session.SubmittedReports}/{ClassroomSession.LabCount}");
        Metric(176, "Журналы", $"{session.VerifiedAttendanceLabs}/{ClassroomSession.LabCount}");
        Metric(233, "Замечания", session.Reports.Count.ToString());
        Metric(290, "Телефоны сданы", session.PhonesSurrendered.ToString());
        Button(PrimaryButton, "Сыграть ещё", point, true);
        Button(SecondaryButton, "В главное меню", point, false);
    }

    private void Metric(float y, string label, string value)
    {
        Fill(new Rect(690, y, 218, 1), Panel);
        GUI.Label(new Rect(690, y + 7, 185, 38), label, bodyStyle);
        GUI.Label(new Rect(865, y + 7, 43, 38), value, metricStyle);
    }

    private void Button(Rect rect, string value, Vector2 point, bool primary)
    {
        bool hovered = !reloading && rect.Contains(point);
        Fill(rect, primary ? (hovered ? White : Mint) : (hovered ? Raised : Panel));
        if (!primary) Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), Muted);
        buttonStyle.normal.textColor = primary ? Ink : White;
        GUI.Label(rect, value, buttonStyle);
    }

    private GUIStyle Style(int size, Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft) =>
        new(GUI.skin.label) { font = font, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = alignment, normal = { textColor = color } };

    private static float Scale => Mathf.Max(0.01f, Mathf.Min(Screen.width / Width, Screen.height / Height) * .9f);
    private static Vector2 Offset => new((Screen.width - Width * Scale) * .5f, (Screen.height - Height * Scale) * .5f);

    private static Vector2 Pointer(Mouse mouse)
    {
        if (mouse == null) return Vector2.negativeInfinity;
        Vector2 point = mouse.position.ReadValue();
        return (new Vector2(point.x, Screen.height - point.y) - Offset) / Scale;
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void Pause()
    {
        Time.timeScale = 0f;
        paused = true;
    }

    internal void ReleasePause()
    {
        if (!paused) return;
        Time.timeScale = normalTimeScale;
        paused = false;
    }

    private void Reload(bool playImmediately)
    {
        reloading = true;
        restartIntoClassroom = playImmediately;
        ReleasePause();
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
