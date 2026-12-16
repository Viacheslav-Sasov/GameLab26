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
        veyonTask = ComputerUI.Panel(desktop.transform, "Открыть Veyon", new Vector2(600, 458), new Vector2(162, 38), Slate);
        Text label = ComputerUI.Label(veyonTask.transform, ScreenFont, "Veyon", new Vector2(8, 4), new Vector2(146, 30), 18, Color.white);
        label.alignment = TextAnchor.MiddleCenter;
        string[] names = new string[students.Length];
        bool[] present = new bool[students.Length];
        for (int i = 0; i < students.Length; i++)
        {
            names[i] = students[i].StudentName;
            present[i] = students[i].IsPresent;
        }
        ClassroomSession session = new ClassroomSession(names, present);
        for (int i = 0; i < students.Length; i++) students[i].Record = session.Students[i];
        journal = new ClassroomJournal(sectionPages, ScreenFont, session);
        veyon = new VeyonMonitor(desktop.transform, ScreenFont, students, session);
    }

    internal void Initialize(Texture lockWallpaper)
    {
        surface = (RectTransform)transform;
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
}
