using UnityEngine;
using UnityEngine.UI;

// An in-game Veyon window. Input is routed by the desk's existing ray pointer.
internal sealed class VeyonMonitor
{
    private readonly RectTransform root;
    private readonly RectTransform grid;
    private readonly RectTransform detail;
    private readonly Image close;
    private readonly Image back;
    private readonly RectTransform[] tiles;
    private readonly StudentComputer[] students;
    private readonly Font font;
    private readonly Text heading;
    private readonly Text notes;
    private readonly Image capture;
    private readonly Image report;
    private readonly ClassroomSession session;
    private readonly ClassroomSession.Evidence[] evidence;
    private StudentScreenView enlarged;
    private readonly StudentScreenView savedScreen;
    private readonly Image viewSnapshot;
    private readonly Text snapshotButtonLabel;
    private int selected = -1;
    public bool Visible => root.gameObject.activeSelf;

    public VeyonMonitor(Transform desktop, Font font, StudentComputer[] students, ClassroomSession session)
    {
        this.session = session;
        evidence = new ClassroomSession.Evidence[students.Length];
        this.students = students;
        this.font = font;
        root = ComputerUI.Panel(desktop, "Veyon Master", new Vector2(24, 14), new Vector2(908, 426), new Color32(232, 238, 243, 255)).rectTransform;
        ComputerUI.Panel(root, "Заголовок", Vector2.zero, new Vector2(908, 44), new Color32(35, 64, 88, 255));
        ComputerUI.Label(root, font, "Veyon Master  ·  Кабинет информатики", new Vector2(16, 10), new Vector2(760, 28), 20, Color.white);
        close = Button(root, "×", new Vector2(858, 5), new Vector2(40, 32));
        heading = ComputerUI.Label(root, font, $"Компьютеры учеников  ·  В сети: {students.Length}  ·  Нажмите на экран", new Vector2(16, 52), new Vector2(876, 25), 16, new Color32(35, 64, 88, 255));
        grid = ComputerUI.Rect(root, "Все компьютеры", new Vector2(16, 84), new Vector2(876, 328));
        tiles = new RectTransform[students.Length];
        for (int i = 0; i < students.Length; i++)
        {
            Vector2 position = new Vector2((i % 5) * 176, (i / 5) * 110);
            RectTransform tile = ComputerUI.Panel(grid, students[i].ComputerName, position, new Vector2(170, 104), Color.white).rectTransform;
            tiles[i] = tile;
            ComputerUI.Label(tile, font, students[i].ComputerName, new Vector2(4, 2), new Vector2(162, 20), 12, new Color32(35, 64, 88, 255));
            StudentScreenView screen = new(tile, font, new Vector2(3, 24), new Vector2(164, 77), true);
            students[i].Observe(screen);
        }
        detail = ComputerUI.Rect(root, "Наблюдение", new Vector2(16, 84), new Vector2(876, 328));
        back = Button(detail, "← Все компьютеры", new Vector2(624, 0), new Vector2(248, 34));
        capture = Button(detail, "Зафиксировать экран", new Vector2(624, 44), new Vector2(248, 34));
        report = Button(detail, "Оформить замечание", new Vector2(624, 88), new Vector2(248, 34));
        viewSnapshot = Button(detail, "Открыть снимок", new Vector2(624, 132), new Vector2(248, 34));
        snapshotButtonLabel = viewSnapshot.GetComponentInChildren<Text>();
        notes = ComputerUI.Label(detail, font, "", new Vector2(630, 178), new Vector2(242, 146), 14, new Color32(35, 64, 88, 255));
        savedScreen = new StudentScreenView(detail, font, Vector2.zero, new Vector2(608, 326), false);
        detail.gameObject.SetActive(false);
        ShowGrid();
        SetVisible(false);
    }

    private Image Button(Transform parent, string caption, Vector2 position, Vector2 size)
    {
        Image button = ComputerUI.Panel(parent, caption, position, size, new Color32(59, 94, 120, 255));
        Text label = ComputerUI.Label(button.transform, font, caption, new Vector2(6, 4), size - new Vector2(12, 8), 15, Color.white);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    public void SetVisible(bool value)
    {
        root.gameObject.SetActive(value);
        if (value) root.SetAsLastSibling();
    }

    public void Reset()
    {
        SetVisible(false);
        ShowGrid();
    }

    public void HandlePointer(Vector3 worldPoint, bool pressed)
    {
        if (!Visible || !pressed) return;
        if (Contains(close.rectTransform, worldPoint)) { SetVisible(false); return; }
        if (selected >= 0)
        {
            if (Contains(back.rectTransform, worldPoint)) ShowGrid();
            else if (Contains(capture.rectTransform, worldPoint))
            {
                StudentComputer student = students[selected];
                evidence[selected] = session.Capture(selected, student.Revision, student.Activity, student.ActivityName,
                    student.Content(), Time.timeSinceLevelLoad, student.Application, student.Progress);
                ShowSnapshot(evidence[selected] != null);
                notes.text = EvidenceText(selected);
            }
            else if (Contains(report.rectTransform, worldPoint))
            {
                session.Report(evidence[selected]);
                notes.text = session.Notice + "\n\n" + EvidenceText(selected);
            }
            else if (viewSnapshot.gameObject.activeSelf && Contains(viewSnapshot.rectTransform, worldPoint))
            {
                ShowSnapshot(!savedScreen.Root.gameObject.activeSelf);
            }
            return;
        }
        for (int i = 0; i < tiles.Length; i++)
        {
            if (!Contains(tiles[i], worldPoint)) continue;
            selected = i;
            grid.gameObject.SetActive(false);
            detail.gameObject.SetActive(true);
            if (enlarged != null)
            {
                enlarged.Root.gameObject.SetActive(false);
                Object.Destroy(enlarged.Root.gameObject);
            }
            enlarged = new StudentScreenView(detail, font, Vector2.zero, new Vector2(608, 326), false);
            students[i].Observe(enlarged);
            ShowSnapshot(false);
            notes.text = EvidenceText(selected);
            break;
        }
    }

    private void ShowSnapshot(bool visible)
    {
        ClassroomSession.Evidence item = evidence[selected];
        if (visible) savedScreen.ShowEvidence(item);
        savedScreen.Root.gameObject.SetActive(visible);
        enlarged.Root.gameObject.SetActive(!visible);
        if (!visible) enlarged.Refresh(students[selected]);
        viewSnapshot.gameObject.SetActive(item != null);
        snapshotButtonLabel.text = visible ? "К прямому эфиру" : "Открыть снимок";
        heading.text = students[selected].ComputerName + (visible ? $"  ·  Снимок · {item.CapturedAt:0} с" : "  ·  Наблюдение в реальном времени");
    }

    private void ShowGrid()
    {
        selected = -1;
        grid.gameObject.SetActive(true);
        detail.gameObject.SetActive(false);
        int online = 0;
        foreach (StudentComputer student in students) if (student.IsPresent) online++;
        heading.text = $"Компьютеры: {students.Length}  ·  В сети: {online}  ·  Нажмите на экран";
    }

    private string EvidenceText(int index)
    {
        ClassroomSession.Evidence item = evidence[index];
        if (item == null) return students[index].IsPresent
            ? "Зафиксируйте экран, затем оформите замечание.\n\nУчебная деятельность не считается нарушением."
            : "Нет подключения.\nРабочее место пустует.\n\nОтметьте отсутствие в Classroom → Участники.";
        return $"Снимок · {item.CapturedAt:0} с\n{item.ActivityName}";
    }

    private static bool Contains(RectTransform rect, Vector3 point) => rect.rect.Contains(rect.InverseTransformPoint(point));
}
