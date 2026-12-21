using UnityEngine;
using UnityEngine.UI;

public sealed class TeacherDeskComputer : MonoBehaviour
{
    private static readonly Color32 Slate = new(47, 66, 88, 255);
    private static readonly Color32 Muted = new(80, 103, 124, 255);
    private static readonly Color32 SignInIdle = new(80, 80, 84, 155);
    private static readonly Color32 SignInHover = new(180, 180, 184, 205);
    private static readonly Color32 TabIdle = new(227, 235, 231, 255);
    private static readonly Color32 TabSelected = new(173, 221, 204, 255);

    [SerializeField] private GameObject signIn;
    [SerializeField] private GameObject desktop;
    [SerializeField] private GameObject classroom;
    [SerializeField] private RawImage lockBackground;
    [SerializeField] private Image signInButton;
    [SerializeField] private Image browserTask;
    [SerializeField] private Image minimizeButton;
    [SerializeField] private Image closeButton;
    [SerializeField] private Image[] sectionButtons;
    [SerializeField] private GameObject[] sectionPages;

    private RectTransform surface;
    private bool ready;
    private bool signedIn;
    private bool browserVisible;
    private float signInHighlight;
    private int selectedSection;
    private Image veyonTask;
    private VeyonMonitor veyon;
    private ClassroomJournal journal;
    public Font ScreenFont => browserTask.GetComponentInChildren<Text>(true) != null
        ? browserTask.GetComponentInChildren<Text>(true).font : GetComponentInChildren<Text>(true).font;

    internal bool Typing => veyon != null && veyon.Typing;

    internal void Tick()
    {
        veyon?.Tick();
    }

    internal void CancelTyping()
    {
        veyon?.CancelNote();
    }

    internal void ConnectStudents(StudentComputer[] students)
    {
        veyonTask = ComputerUI.Panel(desktop.transform, "Открыть Veyon", new Vector2(322, 454), new Vector2(150, 44), Slate);
        Text label = ComputerUI.Label(veyonTask.transform, ScreenFont, "Veyon", new Vector2(6, 2), new Vector2(138, 40), 24, Color.white);
        label.alignment = TextAnchor.MiddleCenter;
        string[] names = System.Array.ConvertAll(StudentComputer.Roster, entry => entry.Name);
        bool[] present = new bool[names.Length];
        for (int i = 0; i < students.Length; i++)
        {
            present[i] = students[i].IsPresent;
        }
        ClassroomSession session = new ClassroomSession(names, present);
        for (int i = 0; i < students.Length; i++) students[i].Record = session.Students[i];
        journal = new ClassroomJournal(sectionPages, ScreenFont, session, students.Length);
        veyon = new VeyonMonitor(desktop.transform, ScreenFont, students, session);
    }

    internal void Initialize(Texture lockWallpaper)
    {
        surface = (RectTransform)transform;
        ApplyReadableLayout();
        lockBackground.gameObject.SetActive(lockWallpaper != null);
        if (lockWallpaper != null)
        {
            lockBackground.texture = lockWallpaper;
            Vector2 size = lockBackground.rectTransform.rect.size;
            float sourceAspect = (float)lockWallpaper.width / lockWallpaper.height;
            float targetAspect = size.x / size.y;
            Vector2 crop = new(Mathf.Min(1f, targetAspect / sourceAspect), Mathf.Min(1f, sourceAspect / targetAspect));
            lockBackground.uvRect = new Rect((Vector2.one - crop) * 0.5f, crop);
        }
        SelectSection(0);
        SetScreen(false, false);
    }

    public void SetScreen(bool powered, bool booting)
    {
        if (!powered)
        {
            if (ready) veyon?.Reset();
            signedIn = false;
            browserVisible = false;
            signInHighlight = 0f;
            if (selectedSection != 0)
                SelectSection(0);
        }

        ready = powered && !booting;
        RefreshScreen();
    }

    private void RefreshScreen()
    {
        signIn.SetActive(ready && !signedIn);
        desktop.SetActive(ready && signedIn);
        classroom.SetActive(browserVisible);
    }

    public void UpdatePointer(Ray pointer, bool pressed)
    {
        if (!ready)
            return;

        Plane front = new(-surface.forward, surface.position);
        Vector2 point = Vector2.positiveInfinity;
        if (front.GetDistanceToPoint(pointer.origin) > 0f && front.Raycast(pointer, out float distance))
            point = surface.InverseTransformPoint(pointer.GetPoint(distance));

        if (!signedIn)
        {
            bool overSignIn = Contains(signInButton, point);
            signInHighlight = Mathf.MoveTowards(signInHighlight, overSignIn ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            signInButton.color = Color.Lerp(SignInIdle, SignInHover, signInHighlight);
            if (overSignIn && pressed)
            {
                signedIn = true;
                browserVisible = true;
                RefreshScreen();
            }
            return;
        }

        bool overTask = Contains(browserTask, point);
        bool overVeyon = veyonTask != null && Contains(veyonTask, point);
        if (veyonTask != null) veyonTask.color = overVeyon ? Muted : Slate;
        if (pressed && overVeyon)
        {
            browserVisible = false;
            veyon.SetVisible(!veyon.Visible);
            RefreshScreen();
            return;
        }
        if (pressed && overTask && veyon != null && veyon.Visible)
            veyon.SetVisible(false);
        if (veyon != null && veyon.Visible)
        {
            if (!float.IsInfinity(point.x)) veyon.HandlePointer(surface.TransformPoint(point), pressed);
            return;
        }
        bool overMinimize = browserVisible && Contains(minimizeButton, point);
        bool overClose = browserVisible && Contains(closeButton, point);
        browserTask.color = overTask ? Muted : Slate;
        minimizeButton.color = overMinimize ? Muted : Slate;
        closeButton.color = overClose ? new Color32(155, 52, 60, 255) : Slate;
        if (browserVisible && selectedSection == 0 && surface.rect.Contains(point) && !pressed)
        {
            float wheel = UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y;
            if (wheel != 0) journal?.Turn(wheel < 0 ? 1 : -1);
        }
        if (!pressed)
            return;

        if (overTask || overMinimize || overClose)
        {
            browserVisible = overTask && !browserVisible;
            if (browserVisible) journal?.Refresh();
            RefreshScreen();
            return;
        }

        if (browserVisible)
        {
            bool changedSection = false;
            for (int i = 0; i < sectionButtons.Length; i++)
            {
                if (Contains(sectionButtons[i], point))
                {
                    SelectSection(i);
                    changedSection = true;
                    break;
                }
            }
            if (!changedSection && !float.IsInfinity(point.x))
                journal?.HandlePointer(selectedSection, surface.TransformPoint(point));
        }
    }

    private void SelectSection(int index)
    {
        journal?.Refresh();
        selectedSection = index;
        for (int i = 0; i < sectionPages.Length; i++)
        {
            sectionPages[i].SetActive(i == index);
            sectionButtons[i].color = i == index ? TabSelected : TabIdle;
        }
    }

    private bool Contains(Image button, Vector2 point)
    {
        if (float.IsInfinity(point.x))
            return false;

        RectTransform buttonRect = button.rectTransform;
        return buttonRect.rect.Contains(buttonRect.InverseTransformPoint(surface.TransformPoint(point)));
    }

    private void ApplyReadableLayout()
    {
        // The monitor fills a smaller portion of the screen than the old stand-alone view,
        // so menus and text are laid out in a compact 956x504 canvas with larger readable fonts.
        LayoutSignIn(signIn.transform);
        LayoutDesktop(desktop.transform);
        LayoutBrowser(classroom.transform);
    }

    private static void LayoutSignIn(Transform page)
    {
        PlaceChild(page, "Фон", 0f, 0f, 956f, 504f);
        PlaceChild(page, "Обои", 0f, 0f, 956f, 504f);
        PlaceChild(page, "Затемнение обоев", 0f, 0f, 956f, 504f);
        PlaceChild(page, "Значок профиля", 426f, 132f, 104f, 92f);
        PlaceChild(page, "АК", 426f, 132f, 104f, 92f, 44);
        PlaceChild(page, "Кислюк Анастасия Павловна", 68f, 238f, 820f, 62f, 44);
        PlaceChild(page, "Кнопка входа", 348f, 330f, 260f, 60f);
        PlaceChild(page, "Войти", 348f, 330f, 260f, 60f, 34);
    }

    private static void LayoutDesktop(Transform page)
    {
        PlaceChild(page, "Фон", 0f, 0f, 956f, 504f);
        PlaceChild(page, "Обои", 0f, 0f, 956f, 504f);
        PlaceChild(page, "Панель задач", 0f, 448f, 956f, 56f);
        PlaceChild(page, "Открыть браузер", 14f, 454f, 300f, 44f);
        PlaceChild(page, "Google Classroom", 14f, 454f, 300f, 44f, 24);
        PlaceChild(page, "АК", 886f, 454f, 54f, 44f, 24);
    }

    private static void LayoutBrowser(Transform browser)
    {
        PlaceChild(browser, "Рамка окна", 18f, 10f, 920f, 426f);
        PlaceChild(browser, "Панель вкладок", 26f, 16f, 904f, 56f);
        PlaceChild(browser, "Активная вкладка", 36f, 22f, 360f, 44f);
        PlaceChild(browser, "Google Classroom", 50f, 22f, 330f, 44f, 30);
        PlaceChild(browser, "Свернуть браузер", 824f, 24f, 46f, 40f);
        PlaceChild(browser, "−", 824f, 24f, 46f, 40f, 30);
        PlaceChild(browser, "Закрыть браузер", 876f, 24f, 46f, 40f);
        PlaceChild(browser, "×", 876f, 24f, 46f, 40f, 30);
        PlaceChild(browser, "Адресная строка", 26f, 72f, 904f, 52f);
        PlaceChild(browser, "Адрес", 38f, 81f, 880f, 34f);
        PlaceChild(browser, "Адрес курса ТРПО", 50f, 81f, 856f, 34f, 24);
        PlaceChild(browser, "Фон страницы", 26f, 124f, 904f, 306f);
        PlaceChild(browser, "Полоса разделов", 26f, 124f, 904f, 58f);

        Transform[] tabs = { browser.Find("Раздел Лента"), browser.Find("Раздел Задания"), browser.Find("Раздел Участники") };
        Transform[] labels = { browser.Find("Лента"), browser.Find("Задания"), browser.Find("Участники") };
        for (int i = 0; i < 3; i++)
        {
            float x = 40f + i * 200f;
            if (tabs[i] != null) Place(tabs[i], x, 132f, 190f, 42f);
            if (labels[i] != null) Place(labels[i], x, 132f, 190f, 42f, 28);
        }

        // The journal/board pages are generated at runtime; old static placeholders are no longer needed.
        foreach (string hidden in new[] { "Шапка курса", "ТРПО", "Кислюк Анастасия Павловна" })
        {
            Transform t = browser.Find(hidden);
            if (t != null) t.gameObject.SetActive(false);
        }
    }

    private static void PlaceChild(Transform parent, string name, float x, float y, float width, float height, int fontSize = 0)
    {
        Transform child = parent.Find(name);
        if (child == null) return;
        Place(child, x, y, width, height, fontSize);
    }

    private static void Place(Transform target, float x, float y, float width, float height, int fontSize = 0)
    {
        var rect = (RectTransform)target;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        if (fontSize > 0)
        {
            var text = target.GetComponent<Text>();
            if (text != null) text.fontSize = fontSize;
        }
    }
}
