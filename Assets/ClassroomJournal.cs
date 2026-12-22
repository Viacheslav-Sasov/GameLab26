using UnityEngine;
using UnityEngine.UI;

internal sealed class ClassroomJournal
{
    private readonly ClassroomSession session;
    private readonly RectTransform[] attendanceButtons;
    private readonly Text[] attendanceLabels;
    private readonly Text[] variantLabels;
    private readonly Text[] boardLabels = new Text[4];
    private readonly RectTransform[] boardCards = new RectTransform[4];
    private readonly Text[] notices = new Text[3];
    private readonly Image check;
    private readonly Image rollCall;
    private readonly System.Action startRollCall;
    private readonly Image phones;
    private readonly Image previous;
    private readonly Image next;
    private readonly Image nextLab, assign, addVariant;
    private readonly Text nextLabLabel;
    private readonly Text variantHeading;
    private readonly RectTransform snapshotPanel;
    private readonly StudentScreenView snapshotScreen;
    private readonly Text snapshotCaption;
    private readonly Image closeSnapshot;
    private int boardPage;
    private int snapshotIndex;
    private readonly Text pageNumber, photoNumber;
    private readonly Image newer, older;
    private static readonly Color32 Ink = new(31, 49, 64, 255);
    private static readonly Color32 Muted = new(81, 101, 113, 255);
    private static readonly Color32 Accent = new(25, 104, 99, 255);
    private static readonly Color32 Pale = new(233, 243, 242, 255);
    private static readonly Color32 Line = new(218, 227, 232, 255);
    private readonly Text[] variantNumbers, variantExtras, attendanceMarks;
    private readonly Image[] markBackgrounds;
    private readonly Text boardEmpty, boardCount;
    private readonly Text[] boardNames = new Text[4], boardReasons = new Text[4];
    private readonly Image[] boardImages = new Image[4];
    private readonly RectTransform reportForm;
    private readonly Image openReport, closeReport, submitReport;
    private readonly Image[] minus = new Image[3], plus = new Image[3];
    private readonly Text[] formValues = new Text[3];
    private readonly Text formHeading, formNotice;
    private readonly int[] draftCounts = new int[3];
    private int formLab;
    private bool formDirty;

    private readonly int computerCount;

    public ClassroomJournal(GameObject[] pages, Font font, ClassroomSession session, int computerCount, System.Action startRollCall)
    {
        this.startRollCall = startRollCall;
        this.computerCount = computerCount;
        this.session = session;
        attendanceButtons = new RectTransform[session.Students.Length];
        attendanceLabels = new Text[session.Students.Length];
        variantLabels = new Text[session.Students.Length];
        variantNumbers = new Text[session.Students.Length];
        variantExtras = new Text[session.Students.Length];
        attendanceMarks = new Text[session.Students.Length];
        markBackgrounds = new Image[session.Students.Length];
        RectTransform[] panels = new RectTransform[3];
        string[] headings = { "Доска почёта", "Таблица вариантов", "Журнал · " + session.Students.Length + " чел." };
        for (int i = 0; i < panels.Length; i++)
        {
            panels[i] = ComputerUI.Panel(pages[i].transform, headings[i], new Vector2(24, 182), new Vector2(908, 252), Color.white).rectTransform;
            ComputerUI.Panel(panels[i], "Линия", new Vector2(0, 39), new Vector2(908, 1), Line);
            Text heading = Label(panels[i], font, headings[i], 12, 2, 540, 36, 23, Ink, true);
            if (i == 1) variantHeading = heading;
            ComputerUI.Panel(panels[i], "Статус", new Vector2(0, 220), new Vector2(908, 32), Pale);
            notices[i] = Label(panels[i], font, "", 12, 221, 884, 30, 15, Accent);
            notices[i].resizeTextForBestFit = true;
            notices[i].resizeTextMinSize = 11;
            notices[i].resizeTextMaxSize = 15;
        }
        boardCount = Label(panels[0], font, "", 286, 2, 248, 36, 17, Muted);
        previous = Button(panels[0], font, "‹", new Vector2(730, 5), new Vector2(44, 30), 24);
        pageNumber = Label(panels[0], font, "", 778, 5, 70, 30, 17, Muted);
        pageNumber.alignment = TextAnchor.MiddleCenter;
        next = Button(panels[0], font, "›", new Vector2(852, 5), new Vector2(44, 30), 24);
        boardEmpty = Label(panels[0], font, "Замечаний пока нет.\nЗафиксируйте нарушение в Veyon, чтобы добавить запись.", 30, 74, 848, 110, 22, Muted);
        boardEmpty.alignment = TextAnchor.MiddleCenter;
        for (int i = 0; i < boardLabels.Length; i++)
        {
            Image card = ComputerUI.Panel(panels[0], "Замечание", new Vector2(12 + (i % 2) * 448, 46 + (i / 2) * 86), new Vector2(436, 80), new Color32(245, 248, 250, 255));
            boardImages[i] = card;
            boardCards[i] = card.rectTransform;
            ComputerUI.Panel(card.transform, "Категория", new Vector2(0, 0), new Vector2(4, 80), new Color32(191, 112, 62, 255));
            boardNames[i] = Label(card.transform, font, "", 13, 2, 409, 29, 20, Ink, true);
            boardReasons[i] = Label(card.transform, font, "", 13, 30, 409, 23, 17, new Color32(150, 77, 39, 255));
            boardLabels[i] = Label(card.transform, font, "", 13, 54, 409, 22, 15, Muted);
        }
        snapshotPanel = ComputerUI.Panel(panels[0], "Снимок нарушения", Vector2.zero, new Vector2(908, 252), Color.white).rectTransform;
        snapshotCaption = Label(snapshotPanel, font, "", 12, 3, 690, 36, 22, Ink, true);
        closeSnapshot = Button(snapshotPanel, font, "← К замечаниям", new Vector2(718, 5), new Vector2(178, 32), 17);
        snapshotScreen = new StudentScreenView(snapshotPanel, font, new Vector2(12, 43), new Vector2(636, 198), false);
        newer = Button(snapshotPanel, font, "Предыдущий", new Vector2(664, 62), new Vector2(232, 38), 19);
        photoNumber = Label(snapshotPanel, font, "", 664, 107, 232, 32, 19, Muted);
        photoNumber.alignment = TextAnchor.MiddleCenter;
        older = Button(snapshotPanel, font, "Следующий", new Vector2(664, 146), new Vector2(232, 38), 19);
        snapshotPanel.gameObject.SetActive(false);
        rollCall = Button(panels[2], font, "Перекличка", new Vector2(300, 5), new Vector2(146, 30), 18);
        check = Button(panels[2], font, "Проверить журнал", new Vector2(450, 5), new Vector2(220, 30), 18);
        phones = Button(panels[2], font, "Проверить столы", new Vector2(680, 5), new Vector2(216, 30), 18);
        addVariant = Button(snapshotPanel, font, "Добавить вариант", new Vector2(664, 193), new Vector2(232, 36), 18);
        assign = Button(panels[1], font, "По порядку", new Vector2(298, 5), new Vector2(156, 30), 17);
        nextLab = Button(panels[1], font, "Начать лабораторную", new Vector2(610, 5), new Vector2(286, 30), 18);
        nextLabLabel = nextLab.GetComponentInChildren<Text>();
        openReport = Button(panels[1], font, "Отчёт", new Vector2(464, 5), new Vector2(136, 30), 18);
        int rows = (session.Students.Length + 1) / 2;
        float rowHeight = Mathf.Min(22f, 156f / rows);
        for (int col = 0; col < 2; col++)
        {
            int x = 12 + col * 448;
            Label(panels[1], font, "Студент", x + 8, 40, 248, 22, 14, Muted, true);
            Label(panels[1], font, "Вариант", x + 261, 40, 76, 22, 14, Muted, true);
            Label(panels[1], font, "Доп.", x + 363, 40, 57, 22, 14, Muted, true);
            Label(panels[2], font, "Студент / место", x + 8, 40, 260, 22, 14, Muted, true);
            Label(panels[2], font, "Отметка", x + 294, 40, 134, 22, 14, Muted, true);
        }
        for (int i = 0; i < session.Students.Length; i++)
        {
            Vector2 position = new Vector2(12 + (i / rows) * 448, 62 + (i % rows) * rowHeight);
            Color background = i % 2 == 0 ? new Color32(242, 246, 248, 255) : Color.white;
            Image row = ComputerUI.Panel(panels[2], "Отметка", position, new Vector2(436, rowHeight - 1), background);
            attendanceButtons[i] = row.rectTransform;
            attendanceLabels[i] = RowLabel(row.transform, font, "", 8, 0, 282, rowHeight - 1, 15, Ink);
            markBackgrounds[i] = ComputerUI.Panel(row.transform, "Статус", new Vector2(294, 1), new Vector2(134, rowHeight - 3), Pale);
            attendanceMarks[i] = RowLabel(markBackgrounds[i].transform, font, "", 0, 0, 134, rowHeight - 3, 14, Accent);
            attendanceMarks[i].alignment = TextAnchor.MiddleCenter;
            RectTransform variant = ComputerUI.Panel(panels[1], "Вариант", position, new Vector2(436, rowHeight - 1), background).rectTransform;
            variantLabels[i] = RowLabel(variant, font, "", 8, 0, 246, rowHeight - 1, 15, Ink);
            variantNumbers[i] = RowLabel(variant, font, "", 261, 0, 76, rowHeight - 1, 15, Ink, true);
            variantExtras[i] = RowLabel(variant, font, "", 363, 0, 57, rowHeight - 1, 15, Accent, true);
        }
        reportForm = ComputerUI.Panel(panels[1], "Отчёт о занятии", Vector2.zero, new Vector2(908, 252), Color.white).rectTransform;
        formHeading = Label(reportForm, font, "", 16, 3, 660, 35, 23, Ink, true);
        closeReport = Button(reportForm, font, "← К вариантам", new Vector2(718, 5), new Vector2(178, 32), 17);
        string[] fields = { "Присутствовали", "Отсутствовали", "Замечаний за лабораторную" };
        for (int i = 0; i < fields.Length; i++)
        {
            int x = 16 + i * 296;
            RectTransform field = ComputerUI.Panel(reportForm, fields[i], new Vector2(x, 48), new Vector2(284, 102), Pale).rectTransform;
            Text title = Label(field, font, fields[i], 6, 5, 272, 26, 17, Ink, true);
            title.alignment = TextAnchor.MiddleCenter;
            minus[i] = Button(field, font, "−", new Vector2(24, 40), new Vector2(52, 42), 26);
            plus[i] = Button(field, font, "+", new Vector2(208, 40), new Vector2(52, 42), 26);
            formValues[i] = Label(field, font, "0", 85, 40, 114, 42, 30, Ink, true);
            formValues[i].alignment = TextAnchor.MiddleCenter;
        }
        submitReport = Button(reportForm, font, "Проверить и сдать", new Vector2(16, 162), new Vector2(250, 36), 20);
        formNotice = Label(reportForm, font, "", 16, 204, 876, 44, 16, Accent);
        formNotice.resizeTextForBestFit = true;
        formNotice.resizeTextMinSize = 13;
        formNotice.resizeTextMaxSize = 16;
        reportForm.gameObject.SetActive(false);
        Refresh();
    }

    private static Text Label(Transform parent, Font font, string text, float x, float y, float w, float h, int size, Color color, bool bold = false)
    {
        Text label = ComputerUI.Label(parent, font, text, new Vector2(x, y), new Vector2(w, h), size, color);
        label.alignment = TextAnchor.MiddleLeft;
        if (bold) label.fontStyle = FontStyle.Bold;
        return label;
    }

    private static Text RowLabel(Transform parent, Font font, string text, float x, float y, float w, float h, int size, Color color, bool bold = false)
    {
        Text label = Label(parent, font, text, x, y, w, h, size, color, bold);
        // A TrueType line box can be taller than its visible glyphs. Unity's default
        // Truncate suppresses the entire first line at the compact 15-person row height.
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        return label;
    }

    private static Image Button(Transform parent, Font font, string text, Vector2 position, Vector2 size, int fontSize)
    {
        Image button = ComputerUI.Panel(parent, text, position, size, Accent);
        Text label = Label(button.transform, font, text, 6, 0, size.x - 12, size.y, fontSize, Color.white);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    public void Hover(int section, Vector3 point)
    {
        void Highlight(Image image, bool enabled = true)
        {
            image.color = !enabled ? new Color32(156, 170, 173, 255) : Contains(image.rectTransform, point) ?
                new Color32(39, 139, 132, 255) : Accent;
        }
        if (section == 0)
        {
            if (snapshotPanel.gameObject.activeSelf)
            { Highlight(closeSnapshot); Highlight(newer); Highlight(older); }
            else
            {
                Highlight(previous); Highlight(next);
                for (int i = 0; i < boardCards.Length; i++)
                    boardImages[i].color = Contains(boardCards[i], point) ? Pale : new Color32(245, 248, 250, 255);
            }
        }
        else if (section == 1)
        {
            if (reportForm.gameObject.activeSelf)
            {
                Highlight(closeReport); Highlight(submitReport);
                for (int i = 0; i < 3; i++) { Highlight(minus[i]); Highlight(plus[i]); }
            }
            else { Highlight(nextLab, session.Preparing ? session.Ready : session.CanPrepareNextLab); Highlight(assign); Highlight(openReport); }
        }
        else
        {
            Highlight(rollCall); Highlight(check); Highlight(phones);
            for (int i = 0; i < attendanceButtons.Length; i++)
                attendanceButtons[i].GetComponent<Image>().color = Contains(attendanceButtons[i], point) ? Pale :
                    i % 2 == 0 ? new Color32(242, 246, 248, 255) : Color.white;
        }
    }

    public void OpenReport()
    {
        reportForm.gameObject.SetActive(true);
        Refresh();
    }

    public void HandlePointer(int section, Vector3 point)
    {
        if (section == 1)
        {
            if (reportForm.gameObject.activeSelf)
            {
                if (Contains(closeReport.rectTransform, point)) reportForm.gameObject.SetActive(false);
                else if (Contains(submitReport.rectTransform, point))
                {
                    session.SubmitLessonReport(draftCounts[0], draftCounts[1], draftCounts[2]);
                    formDirty = false;
                }
                else for (int i = 0; i < 3; i++)
                {
                    int max = i < 2 ? session.Students.Length : session.CurrentLabIncidentCount;
                    if (Contains(minus[i].rectTransform, point)) { draftCounts[i] = Mathf.Max(0, draftCounts[i] - 1); formDirty = true; }
                    if (Contains(plus[i].rectTransform, point)) { draftCounts[i] = Mathf.Min(max, draftCounts[i] + 1); formDirty = true; }
                }
                Refresh();
                return;
            }
            if (Contains(openReport.rectTransform, point)) reportForm.gameObject.SetActive(true);
            else if (Contains(nextLab.rectTransform, point))
            {
                if (session.Preparing) session.StartNextLab();
                else session.PrepareNextLab();
            }
            else if (session.Preparing && Contains(assign.rectTransform, point)) session.AssignInOrder();
            else if (session.Preparing)
                for (int i = 0; i < variantLabels.Length; i++)
                    if (Contains((RectTransform)variantLabels[i].transform.parent, point))
                    { session.ToggleVariant(i); break; }
        }
        if (section == 2)
        {
            if (Contains(rollCall.rectTransform, point)) startRollCall?.Invoke();
            else if (Contains(check.rectTransform, point)) session.CheckAttendance();
            else if (Contains(phones.rectTransform, point)) session.CountPhones();
            else for (int i = 0; i < attendanceButtons.Length; i++)
                if (Contains(attendanceButtons[i], point)) { session.CycleAttendance(i); break; }
        }
        if (section == 0)
        {
            if (snapshotPanel.gameObject.activeSelf)
            {
                if (Contains(closeSnapshot.rectTransform, point)) snapshotPanel.gameObject.SetActive(false);
                else if (addVariant.gameObject.activeSelf && Contains(addVariant.rectTransform, point))
                {
                    session.AddVariant(session.Reports[snapshotIndex]);
                    Refresh();
                }
                else if (Contains(newer.rectTransform, point)) Turn(-1);
                else if (Contains(older.rectTransform, point)) Turn(1);
                return;
            }
            if (Contains(previous.rectTransform, point)) { Turn(-1); return; }
            else if (Contains(next.rectTransform, point)) { Turn(1); return; }
            else
            {
                for (int i = 0; i < boardCards.Length; i++)
                {
                    int index = ReportIndex(i);
                    if (index < 0 || !Contains(boardCards[i], point)) continue;
                    snapshotIndex = index;
                    snapshotPanel.gameObject.SetActive(true);
                    Refresh();
                    return;
                }
            }
        }
        Refresh();
    }

    private int LastPage => Mathf.Max(0, (session.Reports.Count - 1) / boardCards.Length);

    public void Turn(int direction)
    {
        if (snapshotPanel.gameObject.activeSelf)
            snapshotIndex = Mathf.Clamp(snapshotIndex - direction, 0, session.Reports.Count - 1);
        else
            boardPage = Mathf.Clamp(boardPage + direction, 0, LastPage);
        Refresh();
    }

    public void Refresh()
    {
        if (formLab != session.Lab)
        {
            formLab = session.Lab;
            System.Array.Clear(draftCounts, 0, draftCounts.Length);
            formDirty = true;
        }
        formHeading.text = $"Отчёт о занятии · ЛР № {session.Lab}";
        for (int i = 0; i < 3; i++) formValues[i].text = draftCounts[i].ToString();
        formNotice.text = formDirty ? "Сверьте журнал присутствующих и замечания за текущую лабораторную."
            : session.AllReportsSubmitted ? "Все отчёты приняты. " + session.Summary
            : session.LessonReportSubmitted ? $"Отчёт принят · Всего сдано: {session.SubmittedReports}/5" : session.Notice;
        int count = session.Reports.Count;
        if (snapshotPanel.gameObject.activeSelf)
        {
            var item = session.Reports[snapshotIndex];
            boardPage = (count - 1 - snapshotIndex) / boardCards.Length;
            snapshotCaption.text = $"{session.Students[item.StudentIndex].Name}  ·  ЛР № {item.Lab}  ·  {item.ActivityName}  ·  {item.CapturedAt:0} с";
            snapshotScreen.ShowEvidence(item);
            addVariant.gameObject.SetActive(session.CanAddVariant(item));
            photoNumber.text = $"{count - snapshotIndex} / {count}";
            newer.gameObject.SetActive(snapshotIndex < count - 1);
            older.gameObject.SetActive(snapshotIndex > 0);
        }
        pageNumber.text = $"{boardPage + 1} / {LastPage + 1}";
        previous.gameObject.SetActive(boardPage > 0);
        next.gameObject.SetActive(boardPage < LastPage);
        for (int i = 0; i < session.Students.Length; i++)
        {
            ClassroomSession.Student student = session.Students[i];
            string mark = student.Mark == ClassroomSession.Attendance.Present ? "Присутствует"
                : student.Mark == ClassroomSession.Attendance.Absent ? "Отсутствует" : "Не проверен";
            string station = i < computerCount ? $"ПК-{i + 1:00}" : "Без ПК";
            attendanceLabels[i].text = $"{station}  {student.Name}";
            attendanceMarks[i].text = mark;
            bool present = student.Mark == ClassroomSession.Attendance.Present;
            bool absent = student.Mark == ClassroomSession.Attendance.Absent;
            attendanceMarks[i].color = present ? new Color32(23, 104, 69, 255) : absent ? new Color32(159, 55, 53, 255) : Muted;
            markBackgrounds[i].color = present ? new Color32(220, 241, 229, 255) : absent ? new Color32(252, 229, 226, 255) : new Color32(232, 237, 241, 255);
            variantLabels[i].text = student.Name;
            variantNumbers[i].text = !student.IsPresent ? "—" : student.Variant == 0 ? "+" : student.Variant.ToString();
            variantExtras[i].text = student.ExtraVariants > 0 ? "+" + student.ExtraVariants : "—";
        }
        foreach (Text notice in notices) notice.text = session.Notice;
        variantHeading.text = $"Варианты · ЛР № {session.Lab}";
        boardCount.text = $"Записей: {count}";
        boardEmpty.gameObject.SetActive(count == 0);
        assign.gameObject.SetActive(session.Preparing);
        if (session.Preparing) notices[1].text = session.Ready ? "Варианты распределены. Можно начать работу." : "Нажимайте на имена по очереди. Повторный клик освобождает номер.";
        nextLabLabel.text = session.Preparing ? $"Начать лабораторную № {session.Lab}"
            : !session.HasNextLab ? "Сдайте итоговый отчёт"
            : session.CanPrepareNextLab ? $"Подготовить ЛР № {session.Lab + 1}" : "Сначала сдайте отчёт";
        nextLab.color = (session.Preparing ? session.Ready : session.CanPrepareNextLab) ? Accent : new Color32(156, 170, 173, 255);
        for (int i = 0; i < boardLabels.Length; i++)
        {
            int index = ReportIndex(i);
            boardCards[i].gameObject.SetActive(index >= 0);
            if (index < 0) continue;
            ClassroomSession.Evidence report = session.Reports[index];
            ClassroomSession.Student student = session.Students[report.StudentIndex];
            boardNames[i].text = student.Name;
            boardReasons[i].text = report.ActivityName;
            boardLabels[i].text = $"ЛР {report.Lab} · {report.CapturedAt:0} с   ·   " + (report.Activity == 13 ? "Открыть запись" : "Открыть снимок");

        }
    }

    private int ReportIndex(int slot) => session.Reports.Count - 1 - boardPage * boardCards.Length - slot;

    private static bool Contains(RectTransform rect, Vector3 point) =>
        rect.gameObject.activeInHierarchy && rect.rect.Contains(rect.InverseTransformPoint(point));
}
