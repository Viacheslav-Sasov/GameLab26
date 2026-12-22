using UnityEngine;
using UnityEngine.InputSystem;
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
    private readonly Image publish, addVariant;
    private readonly Image screenLock;
    private readonly Text lockLabel;
    private readonly Image noteButton;
    private readonly Text noteButtonLabel;
    private readonly RectTransform notePanel;
    private readonly Text noteField;
    private readonly Image noteSend;
    private readonly Image noteCancel;
    private readonly ClassroomSession session;
    private readonly ClassroomSession.Evidence[] evidence;
    private StudentScreenView enlarged;
    private readonly StudentScreenView savedScreen;
    private readonly Image viewSnapshot;
    private readonly Text snapshotButtonLabel;
    private int selected = -1;
    private string draft = "";
    private bool noteOpen;
    private int seenLab;
    private Keyboard typedOn;
    public bool Visible => root.gameObject.activeSelf;
    public bool Typing => noteOpen;

    public VeyonMonitor(Transform desktop, Font font, StudentComputer[] students, ClassroomSession session)
    {
        this.session = session;
        seenLab = session.Lab;
        evidence = new ClassroomSession.Evidence[students.Length];
        this.students = students;
        this.font = font;
        root = ComputerUI.Panel(desktop, "Veyon Master", new Vector2(18, 12), new Vector2(920, 428), new Color32(232, 238, 243, 255)).rectTransform;
        ComputerUI.Panel(root, "Заголовок", Vector2.zero, new Vector2(920, 54), new Color32(35, 64, 88, 255));
        ComputerUI.Label(root, font, "Veyon Master  ·  Кабинет информатики", new Vector2(18, 10), new Vector2(790, 36), 30, Color.white);
        close = Button(root, "×", new Vector2(860, 8), new Vector2(46, 38), 28);
        int online = System.Array.FindAll(students, student => student.IsPresent).Length;
        heading = ComputerUI.Label(root, font, $"Компьютеры учеников  ·  В сети: {online} из {students.Length}  ·  Нажмите на экран", new Vector2(18, 62), new Vector2(884, 28), 22, new Color32(35, 64, 88, 255));
        grid = ComputerUI.Rect(root, "Все компьютеры", new Vector2(18, 96), new Vector2(884, 320));
        tiles = new RectTransform[students.Length];
        for (int i = 0; i < students.Length; i++)
        {
            Vector2 position = new Vector2((i % 5) * 176, (i / 5) * 106);
            RectTransform tile = ComputerUI.Panel(grid, students[i].ComputerName, position, new Vector2(168, 100), Color.white).rectTransform;
            tiles[i] = tile;
            Text caption = ComputerUI.Label(tile, font, students[i].ComputerName, new Vector2(6, 2), new Vector2(156, 22), 16, new Color32(35, 64, 88, 255));
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 10;
            caption.resizeTextMaxSize = 16;
            StudentScreenView screen = new(tile, font, new Vector2(4, 26), new Vector2(160, 70), true);
            students[i].Observe(screen);
        }
        detail = ComputerUI.Rect(root, "Наблюдение", new Vector2(18, 96), new Vector2(884, 320));
        back = Button(detail, "← Все компьютеры", new Vector2(636, 0), new Vector2(248, 36), 19);
        capture = Button(detail, "Зафиксировать экран", new Vector2(636, 40), new Vector2(248, 36), 20);
        publish = Button(detail, "На доску почёта", new Vector2(636, 80), new Vector2(248, 36), 20);
        addVariant = Button(detail, "Добавить вариант", new Vector2(636, 80), new Vector2(248, 36), 20);
        screenLock = Button(detail, "", new Vector2(636, 120), new Vector2(248, 36), 18);
        lockLabel = screenLock.GetComponentInChildren<Text>();
        noteButton = Button(detail, "Написать замечание", new Vector2(636, 160), new Vector2(248, 36), 20);
        noteButtonLabel = noteButton.GetComponentInChildren<Text>();
        viewSnapshot = Button(detail, "Открыть снимок", new Vector2(636, 200), new Vector2(248, 36), 20);
        snapshotButtonLabel = viewSnapshot.GetComponentInChildren<Text>();
        notes = ComputerUI.Label(detail, font, "", new Vector2(642, 238), new Vector2(236, 72), 14, new Color32(35, 64, 88, 255));
        savedScreen = new StudentScreenView(detail, font, Vector2.zero, new Vector2(620, 300), false);

        notePanel = ComputerUI.Panel(detail, "Замечание словами", Vector2.zero, new Vector2(620, 300), new Color32(20, 28, 40, 245)).rectTransform;
        ComputerUI.Label(notePanel, font, "Замечание на экран ученика", new Vector2(18, 14), new Vector2(584, 38), 26, Color.white);
        Image notePaper = ComputerUI.Panel(notePanel, "Рамка замечания", new Vector2(14, 54), new Vector2(592, 172), new Color32(186, 106, 44, 255));
        ComputerUI.Panel(notePaper.transform, "Бумага", new Vector2(2, 2), new Vector2(588, 168), new Color32(255, 247, 231, 255));
        noteField = ComputerUI.Label(notePaper.transform, font, "", new Vector2(12, 8), new Vector2(568, 152), 22, new Color32(62, 42, 24, 255));
        ComputerUI.Label(notePanel, font, "Печатайте на клавиатуре · Enter — отправить · Backspace — стереть.\nПустое поле снимает замечание с экрана.",
            new Vector2(18, 230), new Vector2(586, 32), 14, new Color32(164, 188, 204, 255));
        noteSend = Button(notePanel, "Отправить ученику", new Vector2(14, 266), new Vector2(250, 28), 17);
        noteCancel = Button(notePanel, "Отмена", new Vector2(276, 266), new Vector2(150, 28), 17);
        notePanel.gameObject.SetActive(false);
        detail.gameObject.SetActive(false);
        ShowGrid();
        SetVisible(false);
    }

    private Image Button(Transform parent, string caption, Vector2 position, Vector2 size, int fontSize)
    {
        Image button = ComputerUI.Panel(parent, caption, position, size, new Color32(59, 94, 120, 255));
        Text label = ComputerUI.Label(button.transform, font, caption, new Vector2(6, 0), new Vector2(size.x - 12, size.y), fontSize, Color.white);
        label.alignment = TextAnchor.MiddleCenter;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        return button;
    }

    public void SetVisible(bool value)
    {
        if (!value) CloseNote();
        root.gameObject.SetActive(value);
        if (value) root.SetAsLastSibling();
        if (value && selected >= 0)
        {
            ShowSnapshot(savedScreen.Root.gameObject.activeSelf);
            notes.text = EvidenceText(selected);
        }
    }

    public void Reset()
    {
        SetVisible(false);
        ShowGrid();
    }

    public void HandlePointer(Vector3 worldPoint, bool pressed)
    {
        if (!Visible || !pressed) return;
        if (noteOpen)
        {
            if (Contains(noteSend.rectTransform, worldPoint)) SendNote();
            else if (Contains(noteCancel.rectTransform, worldPoint)) CloseNote();
            return;
        }
        if (Contains(close.rectTransform, worldPoint)) { SetVisible(false); return; }
        if (selected >= 0)
        {
            if (Contains(back.rectTransform, worldPoint)) ShowGrid();
            else if (capture.gameObject.activeSelf && Contains(capture.rectTransform, worldPoint))
            {
                StudentComputer student = students[selected];
                evidence[selected] = session.Capture(selected, student.Revision, student.Activity, student.ActivityName,
                    student.Content(), Time.timeSinceLevelLoad, student.Application, student.Progress);
                if (student.Record.Lab == 0)
                {
                    notes.text = "Сначала распределите варианты и начните работу во вкладке «Задания».";
                    ShowSnapshot(false);
                    return;
                }
                ShowSnapshot(evidence[selected] != null);
                notes.text = EvidenceText(selected);
            }
            else if (publish.gameObject.activeSelf && Contains(publish.rectTransform, worldPoint))
            {
                if (session.Report(evidence[selected]))
                {
                    if (ClassroomSession.IsSuspicious(students[selected].Activity)) students[selected].ResumeCoursework();
                    ShowSnapshot(false);
                }
                notes.text = session.Notice;
                UpdateNoteButton();
            }
            else if (addVariant.gameObject.activeSelf && Contains(addVariant.rectTransform, worldPoint))
            {
                if (session.AddVariant(evidence[selected])) notes.text = session.Notice;
                ShowSnapshot(false);
            }
            else if (Contains(screenLock.rectTransform, worldPoint))
            {
                if (session.ToggleLock(selected))
                {
                    students[selected].RefreshScreens();
                    ShowSnapshot(false);
                    notes.text = session.Notice;
                }
                else notes.text = "Блокировка доступна после третьего замечания на доске почёта.";
            }
            else if (Contains(noteButton.rectTransform, worldPoint)) OpenNote();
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
            enlarged = new StudentScreenView(detail, font, Vector2.zero, new Vector2(620, 300), false);
            students[i].Observe(enlarged);
            ShowSnapshot(false);
            notes.text = EvidenceText(selected);
            UpdateNoteButton();
            break;
        }
    }

    // Characters arrive from the Input System so the teacher can type the remark in any layout.
    public void Tick()
    {
        if (session.Lab != seenLab)
        {
            seenLab = session.Lab;
            CloseNote();
            System.Array.Clear(evidence, 0, evidence.Length);
            if (selected >= 0)
            {
                ShowSnapshot(false);
                notes.text = EvidenceText(selected);
                UpdateNoteButton();
            }
        }
        HookKeyboard();
        Keyboard keyboard = Keyboard.current;
        if (!noteOpen || keyboard == null) return;
        if (keyboard.backspaceKey.wasPressedThisFrame && draft.Length > 0)
        {
            draft = draft.Substring(0, draft.Length - 1);
            RefreshNoteField();
        }
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) SendNote();
    }

    public void CancelNote()
    {
        if (noteOpen) CloseNote();
    }

    private void OpenNote()
    {
        if (selected < 0) return;
        StudentComputer student = students[selected];
        if (!student.IsPresent)
        {
            notes.text = "Рабочее место пустует. Писать замечание некому.";
            return;
        }
        if (student.Record == null || !student.Record.HasRemark)
        {
            notes.text = "Сначала добавьте снимок нарушения на доску почёта.";
            return;
        }
        draft = student.Record.Note ?? "";
        noteOpen = true;
        notePanel.gameObject.SetActive(true);
        notePanel.SetAsLastSibling();
        RefreshNoteField();
    }

    private void SendNote()
    {
        if (selected < 0) return;
        bool written = session.WriteNote(selected, draft);
        notes.text = session.Notice + "\n\n" + EvidenceText(selected);
        if (written)
        {
            CloseNote();
            // Show the live screen right away so the teacher sees the frame on the student's PC.
            if (savedScreen.Root.gameObject.activeSelf) ShowSnapshot(false);
            else if (enlarged != null) enlarged.Refresh(students[selected]);
        }
        UpdateNoteButton();
    }

    private void CloseNote()
    {
        noteOpen = false;
        draft = "";
        if (notePanel != null) notePanel.gameObject.SetActive(false);
    }

    private void RefreshNoteField()
    {
        noteField.text = draft.Length == 0 ? "Введите замечание…" : draft + "|";
        noteField.color = draft.Length == 0 ? new Color32(152, 128, 102, 255) : new Color32(62, 42, 24, 255);
    }

    private void UpdateNoteButton()
    {
        bool hasNote = selected >= 0 && students[selected].Record != null &&
            !string.IsNullOrEmpty(students[selected].Record.Note);
        noteButtonLabel.text = hasNote ? "Изменить замечание" : "Написать замечание";
    }

    private void HookKeyboard()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == typedOn) return;
        if (typedOn != null) typedOn.onTextInput -= OnTextInput;
        typedOn = keyboard;
        if (typedOn != null) typedOn.onTextInput += OnTextInput;
    }

    private void OnTextInput(char character)
    {
        if (!noteOpen || char.IsControl(character)) return;
        if (draft.Length >= ClassroomSession.NoteLimit) return;
        draft += character;
        RefreshNoteField();
    }

    private void ShowSnapshot(bool visible)
    {
        ClassroomSession.Evidence item = evidence[selected];
        if (visible) savedScreen.ShowEvidence(item);
        savedScreen.Root.gameObject.SetActive(visible);
        var student = session.Students[selected];
        lockLabel.text = student.Locked ? "Разблокировать ПК" : student.CanLock
            ? "Заблокировать ПК" : $"Блокировка · {student.RemarkCount}/3";
        screenLock.color = student.CanLock ? new Color32(38, 84, 121, 255) : new Color32(103, 118, 132, 255);
        screenLock.gameObject.SetActive(student.IsPresent);
        capture.gameObject.SetActive(!visible && student.IsPresent && !student.Locked);
        publish.gameObject.SetActive(item != null && item.IsViolation && !item.Reported &&
            !session.Preparing && item.Lab == session.Lab);
        addVariant.gameObject.SetActive(session.CanAddVariant(item));
        enlarged.Root.gameObject.SetActive(!visible);
        if (!visible) enlarged.Refresh(students[selected]);
        viewSnapshot.gameObject.SetActive(item != null);
        snapshotButtonLabel.text = visible ? "К прямому эфиру" : "Открыть снимок";
        heading.text = students[selected].ComputerName + (visible ? $"  ·  Снимок · ЛР № {item.Lab} · {item.CapturedAt:0} с"
            : student.Locked ? "  ·  ПК заблокирован" : "  ·  Наблюдение в реальном времени");
    }

    private void ShowGrid()
    {
        CloseNote();
        selected = -1;
        grid.gameObject.SetActive(true);
        foreach (var pc in students) pc.RefreshScreens();
        detail.gameObject.SetActive(false);
        int online = 0;
        foreach (StudentComputer student in students) if (student.IsPresent) online++;
        heading.text = $"Компьютеры: {students.Length}  ·  В сети: {online}  ·  Нажмите на экран";
    }

    private string EvidenceText(int index)
    {
        ClassroomSession.Evidence item = evidence[index];
        string note = students[index].Record?.Note;
        string line = string.IsNullOrEmpty(note) ? "" : $"\n\nНа экране: «{(note.Length > 60 ? note.Substring(0, 60) + "…" : note)}»";
        if (item == null) return (students[index].IsPresent
            ? "Зафиксируйте нарушение, затем добавьте снимок на доску почёта."
            : "Нет подключения.\nРабочее место пустует.\n\nОтметьте отсутствие в Classroom → Участники.") + line;
        string status = item.AssignedVariant > 0 ? $"Назначен вариант {item.AssignedVariant}"
            : item.Reported ? "На доске почёта" : item.ActivityName;
        return $"Снимок · ЛР № {item.Lab} · {item.CapturedAt:0} с\n{status}" + line;
    }

    private static bool Contains(RectTransform rect, Vector3 point) => rect.rect.Contains(rect.InverseTransformPoint(point));
}
