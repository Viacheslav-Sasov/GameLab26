using UnityEngine;
using UnityEngine.UI;

public sealed class TeacherDeskComputer : MonoBehaviour
{
    private static readonly Color32 Slate = new(47, 66, 88, 255);
    private static readonly Color32 Muted = new(80, 103, 124, 255);
    private static readonly Color32 SignInIdle = new(80, 80, 84, 155);
    private static readonly Color32 SignInHover = new(180, 180, 184, 205);
    private static readonly Color32 TabIdle = new(249, 250, 252, 255);
    private static readonly Color32 TabSelected = new(216, 235, 233, 255);
    private readonly Image[] tabIndicators = new Image[3];
    private Text courseProgress;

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
    private TeacherDesktopApps apps;
    internal ClassroomSession Session { get; private set; }
    internal System.Action StartRollCall { get; set; }
    public Font ScreenFont => browserTask.GetComponentInChildren<Text>(true) != null
        ? browserTask.GetComponentInChildren<Text>(true).font : GetComponentInChildren<Text>(true).font;

    internal bool Typing => (veyon != null && veyon.Typing) || (apps != null && apps.Typing);
    internal bool TypingNotebook => apps != null && apps.Typing;

    internal void Tick()
    {
        veyon?.Tick();
        apps?.Tick();
    }

    internal void CancelTyping()
    {
        veyon?.CancelNote();
        apps?.CancelTyping();
    }

    internal void ConnectStudents(StudentComputer[] students)
    {
        veyonTask = ComputerUI.Panel(desktop.transform, "Открыть Veyon", new Vector2(322, 454), new Vector2(150, 44), Slate);
        Text label = ComputerUI.Label(veyonTask.transform, ScreenFont, "Veyon", new Vector2(34, 2), new Vector2(110, 40), 22, Color.white);
        TeacherDesktopApps.DesktopIcon(veyonTask.transform, "veyon", 7, 7, 30);
        label.alignment = TextAnchor.MiddleCenter;
        string[] names = System.Array.ConvertAll(StudentComputer.Roster, entry => entry.Name);
        bool[] present = new bool[names.Length];
        for (int i = 0; i < students.Length; i++)
        {
            present[i] = students[i].IsPresent;
        }
        ClassroomSession session = Session = new ClassroomSession(names, present);
        for (int i = 0; i < students.Length; i++) students[i].Record = session.Students[i];
        journal = new ClassroomJournal(sectionPages, ScreenFont, session, students.Length, () => StartRollCall?.Invoke());
        RefreshJournal();
        veyon = new VeyonMonitor(desktop.transform, ScreenFont, students, session);
        apps = new TeacherDesktopApps(desktop.transform, ScreenFont, session, LaunchApp);
        RefreshScreen();
    }

    internal void ConnectPlayer(ClassroomEvents events) => apps.ConnectPlayer(events);

    internal void RefreshJournal()
    {
        journal?.Refresh();
        if (courseProgress != null && Session != null) courseProgress.text = $"Лабораторная {Session.Lab} из {ClassroomSession.LabCount}";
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
            if (ready) { veyon?.Reset(); apps?.Hide(); }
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
        apps?.SetDesktopVisible(!browserVisible && (veyon == null || !veyon.Visible) && (apps == null || !apps.Visible));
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
        browserTask.color = overTask ? Muted : Slate;
        if (pressed && overVeyon)
        {
            LaunchApp(TeacherDesktopApps.App.Veyon);
            return;
        }
        if (pressed && overTask)
        {
            bool wasVisible = browserVisible;
            veyon?.SetVisible(false);
            apps?.Hide();
            browserVisible = !wasVisible;
            if (browserVisible) RefreshJournal();
            RefreshScreen();
            return;
        }
        bool valid = !float.IsInfinity(point.x);
        if (valid && apps != null && apps.HandleLauncher(surface.TransformPoint(point), pressed,
            !browserVisible && !veyon.Visible && !apps.Visible)) return;
        if (apps != null && apps.Visible)
        {
            if (valid) apps.Pointer(surface.TransformPoint(point), pressed);
            RefreshScreen();
            return;
        }
        if (veyon != null && veyon.Visible)
        {
            if (valid) veyon.HandlePointer(surface.TransformPoint(point), pressed);
            return;
        }
        bool overMinimize = browserVisible && Contains(minimizeButton, point);
        bool overClose = browserVisible && Contains(closeButton, point);
        browserTask.color = overTask ? Muted : Slate;
        minimizeButton.color = overMinimize ? Muted : Slate;
        closeButton.color = overClose ? new Color32(155, 52, 60, 255) : Slate;
        if (browserVisible && selectedSection == 0 && surface.rect.Contains(point) && !pressed)
        {
            float wheel = UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y : 0f;
            if (wheel != 0) journal?.Turn(wheel < 0 ? 1 : -1);
        }
        if (browserVisible)
        {
            for (int i = 0; i < sectionButtons.Length; i++)
                sectionButtons[i].color = i == selectedSection ? TabSelected :
                    Contains(sectionButtons[i], point) ? new Color32(232, 243, 242, 255) : TabIdle;
            journal?.Hover(selectedSection, float.IsInfinity(point.x) ? new Vector3(float.MaxValue, float.MaxValue, float.MaxValue) : surface.TransformPoint(point));
        }
        if (!pressed)
            return;

        if (overMinimize || overClose)
        {
            browserVisible = false;
            if (browserVisible) RefreshJournal();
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
            {
                journal?.HandlePointer(selectedSection, surface.TransformPoint(point));
                RefreshJournal();
            }
        }
    }

    private void LaunchApp(TeacherDesktopApps.App app)
    {
        bool wasVeyon = veyon != null && veyon.Visible;
        bool wasUtility = apps != null && apps.Visible && apps.Active == app;
        browserVisible = false;
        veyon?.SetVisible(false);
        apps?.Hide();
        switch (app)
        {
            case TeacherDesktopApps.App.Course:
            case TeacherDesktopApps.App.Attendance:
            case TeacherDesktopApps.App.Report:
                browserVisible = true;
                if (app == TeacherDesktopApps.App.Attendance) SelectSection(2);
                else if (app == TeacherDesktopApps.App.Report) { SelectSection(1); journal.OpenReport(); }
                RefreshJournal();
                break;
            case TeacherDesktopApps.App.Veyon:
                if (!wasVeyon) veyon?.SetVisible(true);
                break;
            default:
                if (!wasUtility) apps?.Show(app);
                break;
        }
        RefreshScreen();
    }

    private void OnDestroy() => apps?.Dispose();

    private void SelectSection(int index)
    {
        RefreshJournal();
        selectedSection = index;
        for (int i = 0; i < sectionPages.Length; i++)
        {
            sectionPages[i].SetActive(i == index);
            sectionButtons[i].color = i == index ? TabSelected : TabIdle;
            if (tabIndicators[i] != null) tabIndicators[i].gameObject.SetActive(i == index);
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

    private void LayoutDesktop(Transform page)
    {
        PlaceChild(page, "Фон", 0f, 0f, 956f, 504f);
        PlaceChild(page, "Обои", 0f, 0f, 956f, 504f);
        PlaceChild(page, "Панель задач", 0f, 448f, 956f, 56f);
        PlaceChild(page, "Открыть браузер", 14f, 454f, 300f, 44f);
        PlaceChild(page, "Google Classroom", 50f, 454f, 264f, 44f, 22);
        TeacherDesktopApps.DesktopIcon(browserTask.transform, "classroom", 9, 7, 30);
        PlaceChild(page, "АК", 886f, 454f, 54f, 44f, 24);
    }

    private void LayoutBrowser(Transform browser)
    {
        // Compact, original course dashboard, sized for the actual in-world screen.
        PlaceChild(browser, "Рамка окна", 8, 6, 940, 438);
        Tint(browser, "Рамка окна", new Color32(211, 220, 226, 255));
        PlaceChild(browser, "Панель вкладок", 10, 8, 936, 34);
        Tint(browser, "Панель вкладок", new Color32(39, 59, 71, 255));
        PlaceChild(browser, "Активная вкладка", 20, 12, 292, 30);
        Tint(browser, "Активная вкладка", new Color32(249, 250, 252, 255));
        PlaceChild(browser, "Google Classroom", 30, 12, 270, 30, 20);
        Tint(browser, "Google Classroom", Slate);
        PlaceChild(browser, "Свернуть браузер", 850, 10, 42, 30);
        PlaceChild(browser, "−", 850, 10, 42, 30, 24);
        PlaceChild(browser, "Закрыть браузер", 898, 10, 42, 30);
        PlaceChild(browser, "×", 898, 10, 42, 30, 24);
        PlaceChild(browser, "Адресная строка", 10, 42, 936, 36);
        Tint(browser, "Адресная строка", new Color32(231, 236, 240, 255));
        PlaceChild(browser, "Адрес", 22, 47, 912, 26);
        Tint(browser, "Адрес", Color.white);
        PlaceChild(browser, "Адрес курса ТРПО", 34, 47, 888, 26, 17);
        Tint(browser, "Адрес курса ТРПО", Muted);
        PlaceChild(browser, "Фон страницы", 10, 78, 936, 364);
        Tint(browser, "Фон страницы", new Color32(244, 247, 249, 255));
        PlaceChild(browser, "Полоса разделов", 10, 139, 936, 35);
        Tint(browser, "Полоса разделов", new Color32(249, 250, 252, 255));

        foreach (string hidden in new[] { "Шапка курса", "ТРПО", "Кислюк Анастасия Павловна" })
        {
            Transform t = browser.Find(hidden);
            if (t != null) t.gameObject.SetActive(false);
        }
        RectTransform header = ComputerUI.Panel(browser, "Шапка ТРПО", new Vector2(10, 78),
            new Vector2(936, 61), new Color32(25, 86, 91, 255)).rectTransform;
        ComputerUI.Panel(header, "Акцент", Vector2.zero, new Vector2(6, 61), new Color32(105, 207, 181, 255));
        var course = ComputerUI.Label(header, ScreenFont, "ТРПО", new Vector2(22, 5), new Vector2(220, 32), 29, Color.white);
        course.fontStyle = FontStyle.Bold;
        ComputerUI.Label(header, ScreenFont, "Кислюк Анастасия Павловна", new Vector2(22, 37), new Vector2(500, 22), 17, new Color32(221, 244, 240, 255));
        courseProgress = ComputerUI.Label(header, ScreenFont, "", new Vector2(665, 15), new Vector2(249, 34), 20, Color.white);
        courseProgress.alignment = TextAnchor.MiddleRight;

        Transform[] labels = { browser.Find("Лента"), browser.Find("Задания"), browser.Find("Участники") };
        for (int i = 0; i < sectionButtons.Length; i++)
        {
            float x = 24 + i * 180;
            Place(sectionButtons[i].transform, x, 141, 170, 32);
            if (labels[i] != null)
            {
                Place(labels[i], x, 141, 170, 32, 21);
                Tint(browser, labels[i].name, Slate);
                Text label = labels[i].GetComponent<Text>();
                if (label != null) label.alignment = TextAnchor.MiddleCenter;
            }
            tabIndicators[i] = ComputerUI.Panel(sectionButtons[i].transform, "Активный раздел", new Vector2(0, 29), new Vector2(170, 3), new Color32(31, 121, 113, 255));
        }
        foreach (GameObject page in sectionPages)
        {
            foreach (Transform child in page.transform) child.gameObject.SetActive(false);
            page.transform.SetAsLastSibling();
        }
    }

    private static void Tint(Transform parent, string name, Color color)
    {
        Transform target = parent.Find(name);
        if (target == null) return;
        Graphic graphic = target.GetComponent<Graphic>();
        if (graphic != null) graphic.color = color;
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
