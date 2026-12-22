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
    private readonly Image phones;
    private readonly Image previous;
    private readonly Image next;
    private readonly Image nextLab;
    private readonly Image assign;
    private readonly Text nextLabLabel;
    private readonly Text variantHeading;
    private readonly RectTransform snapshotPanel;
    private readonly StudentScreenView snapshotScreen;
    private readonly Text snapshotCaption;
    private readonly Image closeSnapshot;
    private readonly Image addVariant;
    private int boardPage;
    private int snapshotIndex;
    private readonly Text pageNumber, photoNumber;
    private readonly Image newer, older;
    private static readonly Color32 Ink = new(35, 64, 88, 255);

    private readonly int computerCount;

    public ClassroomJournal(GameObject[] pages, Font font, ClassroomSession session, int computerCount)
    {
        this.computerCount = computerCount;
        this.session = session;
        attendanceButtons = new RectTransform[session.Students.Length];
        attendanceLabels = new Text[session.Students.Length];
        variantLabels = new Text[session.Students.Length];
        RectTransform[] panels = new RectTransform[3];
        string[] headings = { "Доска почёта", "Лабораторная № 1 · Таблица вариантов", "Журнал присутствующих" };
        float[] headingWidths = { 740f, 600f, 350f };
        int[] headingSizes = { 30, 25, 26 };
        for (int i = 0; i < panels.Length; i++)
        {
            panels[i] = ComputerUI.Panel(pages[i].transform, headings[i], new Vector2(28, 188), new Vector2(900, 242), new Color32(242, 247, 245, 255)).rectTransform;
            Text heading = ComputerUI.Label(panels[i], font, headings[i], new Vector2(14, 4), new Vector2(headingWidths[i], 36), headingSizes[i], Ink);
            if (i == 1) variantHeading = heading;
            notices[i] = ComputerUI.Label(panels[i], font, "", new Vector2(14, 212), new Vector2(872, 26), 19, Ink);
        }
        previous = Button(panels[0], font, "Назад", new Vector2(570, 4), new Vector2(100, 34), 19);
        pageNumber = ComputerUI.Label(panels[0], font, "", new Vector2(670, 4), new Vector2(116, 34), 19, Ink);
        pageNumber.alignment = TextAnchor.MiddleCenter;
        next = Button(panels[0], font, "Далее", new Vector2(786, 4), new Vector2(100, 34), 19);
        for (int i = 0; i < boardLabels.Length; i++)
        {
            RectTransform card = ComputerUI.Panel(panels[0], "Замечание", new Vector2(14 + (i % 2) * 446, 42 + (i / 2) * 84), new Vector2(428, 80), Color.white).rectTransform;
            boardCards[i] = card;
            boardLabels[i] = ComputerUI.Label(card, font, "", new Vector2(10, 4), new Vector2(408, 72), 19, Ink);
        }
        snapshotPanel = ComputerUI.Panel(panels[0], "Снимок нарушения", Vector2.zero, new Vector2(900, 242), new Color32(242, 247, 245, 255)).rectTransform;
        snapshotCaption = ComputerUI.Label(snapshotPanel, font, "", new Vector2(14, 6), new Vector2(690, 34), 25, Ink);
        closeSnapshot = Button(snapshotPanel, font, "← К замечаниям", new Vector2(724, 6), new Vector2(162, 34), 20);
        snapshotScreen = new StudentScreenView(snapshotPanel, font, new Vector2(14, 46), new Vector2(620, 184), false);
        addVariant = Button(snapshotPanel, font, "Добавить вариант", new Vector2(660, 192), new Vector2(210, 36), 18);
        newer = Button(snapshotPanel, font, "Предыдущий", new Vector2(660, 66), new Vector2(210, 38), 20);
        photoNumber = ComputerUI.Label(snapshotPanel, font, "", new Vector2(660, 106), new Vector2(210, 38), 20, Ink);
        photoNumber.alignment = TextAnchor.MiddleCenter;
        older = Button(snapshotPanel, font, "Следующий", new Vector2(660, 146), new Vector2(210, 38), 20);
        snapshotPanel.gameObject.SetActive(false);
        check = Button(panels[2], font, "Проверить журнал", new Vector2(372, 4), new Vector2(220, 34), 19);
        phones = Button(panels[2], font, "Пересчитать телефоны", new Vector2(602, 4), new Vector2(284, 34), 19);
        assign = Button(panels[1], font, "По порядку", new Vector2(466, 4), new Vector2(144, 34), 18);
        nextLab = Button(panels[1], font, "Начать лабораторную", new Vector2(620, 4), new Vector2(266, 34), 18);
        nextLabLabel = nextLab.GetComponentInChildren<Text>();
        int rows = (session.Students.Length + 1) / 2;
        for (int i = 0; i < session.Students.Length; i++)
        {
            Vector2 position = new Vector2(14 + (i / rows) * 446, 42 + (i % rows) * 21);
            Image row = Button(panels[2], font, "", position, new Vector2(428, 20), 16);
            attendanceButtons[i] = row.rectTransform;
            attendanceLabels[i] = row.GetComponentInChildren<Text>();
            variantLabels[i] = Button(panels[1], font, "", position, new Vector2(428, 20), 16).GetComponentInChildren<Text>();
        }
        Refresh();
    }

    private static Image Button(Transform parent, Font font, string text, Vector2 position, Vector2 size, int fontSize)
    {
        Image button = ComputerUI.Panel(parent, text, position, size, new Color32(214, 232, 225, 255));
        Text label = ComputerUI.Label(button.transform, font, text, new Vector2(6, 0), new Vector2(size.x - 12, size.y), fontSize, Ink);
        label.alignment = TextAnchor.MiddleCenter;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        return button;
    }

    public void HandlePointer(int section, Vector3 point)
    {
        if (section == 1)
        {
            if (Contains(nextLab.rectTransform, point))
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
            if (Contains(check.rectTransform, point)) session.CheckAttendance();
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
        int count = session.Reports.Count;
        if (snapshotPanel.gameObject.activeSelf)
        {
            var item = session.Reports[snapshotIndex];
            boardPage = (count - 1 - snapshotIndex) / boardCards.Length;
            snapshotCaption.text = $"{session.Students[item.StudentIndex].Name}  ·  {item.ActivityName}  ·  {item.CapturedAt:0} с";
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
            attendanceLabels[i].text = $"{station}  {student.Name}  ·  {mark}";
            variantLabels[i].text = !student.IsPresent ? $"{student.Name}  ·  отсутствует"
                : student.Variant == 0 ? $"{student.Name}  ·  назначить"
                : session.Preparing ? $"{student.Name}  ·  вариант {student.Variant}"
                : $"{student.Name}  ·  вариант {student.Variant}  ·  доп.: {student.ExtraVariants}";
            variantLabels[i].transform.parent.GetComponent<Image>().color = session.Preparing && student.IsPresent
                ? (student.Variant == 0 ? new Color32(214, 232, 225, 255) : new Color32(201, 222, 243, 255))
                : Color.white;
        }
        foreach (Text notice in notices) notice.text = session.Notice;
        assign.gameObject.SetActive(session.Preparing);
        if (session.Preparing) notices[1].text = session.Ready
            ? "Варианты распределены. Можно начать работу или изменить номера."
            : "Нажимайте на имена по очереди. Повторный клик освобождает номер.";
        variantHeading.text = session.Preparing ? $"ЛР № {session.Lab + 1} · Раздача вариантов" : $"Лабораторная № {session.Lab} · Таблица вариантов";
        nextLabLabel.text = session.Preparing ? $"Начать лабораторную № {session.Lab + 1}"
            : session.HasNextLab ? $"Подготовить ЛР № {session.Lab + 1}" : "Все лабораторные начаты";
        nextLab.color = (session.Preparing ? session.Ready : session.HasNextLab)
            ? new Color32(214, 232, 225, 255) : new Color32(205, 212, 210, 255);
        for (int i = 0; i < boardLabels.Length; i++)
        {
            int index = ReportIndex(i);
            if (index < 0)
            {
                boardLabels[i].text = i == 0 && session.Reports.Count == 0
                    ? "Замечаний пока нет.\nЗафиксируйте нарушение в Veyon\nи нажмите «На доску почёта»." : "";
                continue;
            }
            ClassroomSession.Evidence report = session.Reports[index];
            ClassroomSession.Student student = session.Students[report.StudentIndex];
            string status = report.AssignedVariant > 0 ? $"Вариант {report.AssignedVariant}"
                : session.CanAddVariant(report) ? "Добавить вариант" : "Открыть снимок";
            boardLabels[i].text = $"{student.Name}  ·  {report.CapturedAt:0} с\n{report.ActivityName}\n{status}";
        }
    }

    private int ReportIndex(int slot) => session.Reports.Count - 1 - boardPage * boardCards.Length - slot;

    private static bool Contains(RectTransform rect, Vector3 point) => rect.rect.Contains(rect.InverseTransformPoint(point));
}
