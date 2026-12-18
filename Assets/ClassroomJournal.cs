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
    private readonly Text nextLabLabel;
    private readonly Text variantHeading;
    private readonly RectTransform snapshotPanel;
    private readonly StudentScreenView snapshotScreen;
    private readonly Text snapshotCaption;
    private readonly Image closeSnapshot;
    private int boardPage;
    private static readonly Color32 Ink = new(35, 64, 88, 255);

    public ClassroomJournal(GameObject[] pages, Font font, ClassroomSession session)
    {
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
        previous = Button(panels[0], font, "←", new Vector2(770, 4), new Vector2(56, 32), 22);
        next = Button(panels[0], font, "→", new Vector2(836, 4), new Vector2(56, 32), 22);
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
        snapshotPanel.gameObject.SetActive(false);
        check = Button(panels[2], font, "Проверить журнал", new Vector2(372, 4), new Vector2(220, 34), 19);
        phones = Button(panels[2], font, "Пересчитать телефоны", new Vector2(602, 4), new Vector2(284, 34), 19);
        nextLab = Button(panels[1], font, "Начать лабораторную", new Vector2(620, 4), new Vector2(266, 34), 18);
        nextLabLabel = nextLab.GetComponentInChildren<Text>();
        for (int i = 0; i < session.Students.Length; i++)
        {
            Vector2 position = new Vector2(14 + (i / 7) * 446, 42 + (i % 7) * 23);
            Image row = Button(panels[2], font, "", position, new Vector2(428, 22), 18);
            attendanceButtons[i] = row.rectTransform;
            attendanceLabels[i] = row.GetComponentInChildren<Text>();
            variantLabels[i] = ComputerUI.Label(panels[1], font, "", position, new Vector2(428, 22), 18, Ink);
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
        if (section == 1 && Contains(nextLab.rectTransform, point)) session.StartNextLab();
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
                return;
            }
            if (Contains(previous.rectTransform, point)) boardPage = Mathf.Max(0, boardPage - 1);
            else if (Contains(next.rectTransform, point)) boardPage = Mathf.Min(Mathf.Max(0, (session.Reports.Count - 1) / 4), boardPage + 1);
            else
            {
                for (int i = 0; i < boardCards.Length; i++)
                {
                    int index = ReportIndex(i);
                    if (index < 0 || !Contains(boardCards[i], point)) continue;
                    ClassroomSession.Evidence item = session.Reports[index];
                    snapshotCaption.text = $"{session.Students[item.StudentIndex].Name}  ·  {item.ActivityName}  ·  {item.CapturedAt:0} с";
                    snapshotScreen.ShowEvidence(item);
                    snapshotPanel.gameObject.SetActive(true);
                    return;
                }
            }
        }
        Refresh();
    }

    public void Refresh()
    {
        for (int i = 0; i < session.Students.Length; i++)
        {
            ClassroomSession.Student student = session.Students[i];
            string mark = student.Mark == ClassroomSession.Attendance.Present ? "Присутствует"
                : student.Mark == ClassroomSession.Attendance.Absent ? "Отсутствует" : "Не проверен";
            attendanceLabels[i].text = $"ПК-{i + 1:00}  {student.Name}  ·  {mark}";
            variantLabels[i].text = $"{student.Name}  ·  вариант {student.Variant}  ·  доп.: {student.ExtraVariants}";
        }
        foreach (Text notice in notices) notice.text = session.Notice;
        variantHeading.text = $"Лабораторная № {session.Lab} · Таблица вариантов";
        nextLabLabel.text = session.HasNextLab ? $"Начать лабораторную № {session.Lab + 1}" : "Все лабораторные начаты";
        nextLab.color = session.HasNextLab ? new Color32(214, 232, 225, 255) : new Color32(205, 212, 210, 255);
        for (int i = 0; i < boardLabels.Length; i++)
        {
            int index = ReportIndex(i);
            if (index < 0)
            {
                boardLabels[i].text = i == 0 && session.Reports.Count == 0
                    ? "Замечаний пока нет.\nНаблюдайте за экранами через Veyon,\nзафиксируйте нарушение и оформите его." : "";
                continue;
            }
            ClassroomSession.Evidence report = session.Reports[index];
            ClassroomSession.Student student = session.Students[report.StudentIndex];
            boardLabels[i].text = $"{student.Name}  ·  {report.CapturedAt:0} с\n{report.ActivityName}\nНажмите, чтобы открыть снимок";
        }
    }

    private int ReportIndex(int slot) => session.Reports.Count - 1 - boardPage * boardCards.Length - slot;

    private static bool Contains(RectTransform rect, Vector3 point) => rect.rect.Contains(rect.InverseTransformPoint(point));
}
