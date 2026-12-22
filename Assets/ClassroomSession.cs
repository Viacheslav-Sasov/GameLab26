using System;
using System.Collections.Generic;

// Session rules are independent of Unity so evidence and penalties can be checked in isolation.
internal sealed class ClassroomSession
{
    internal const int LabCount = 5;
    internal const int NoteLimit = 120;
    internal enum Attendance { Unchecked, Present, Absent }
    internal sealed class Student
    {
        public readonly string Name;
        public readonly bool IsPresent;

        public Attendance Mark;
        public int ExtraVariants;
        public int Variant;
        public int Lab;
        public bool PhoneOnDesk;
        public bool PhoneInTray;
        public float NoiseUntil { get; set; }
        public float AttentionUntil { get; set; }
        public float RollCallUntil { get; set; }
        public bool HasRemark;
        public int RemarkCount { get; internal set; }
        public bool CanLock => IsPresent && RemarkCount >= 3;
        public bool Locked { get; internal set; }
        public string Note;
        public Student(string name, bool present)
        { Name = name; IsPresent = present; }
    }
    internal sealed class Evidence
    {
        public readonly int StudentIndex;
        public readonly int Revision;
        public readonly int Activity;
        public readonly string ActivityName;
        public readonly string Content;
        public readonly float CapturedAt;
        public readonly string Application;
        public readonly float Progress;
        public readonly int Lab;
        public bool Reported { get; internal set; }
        public int AssignedVariant { get; internal set; }
        public bool IsViolation => IsSuspicious(Activity);
        public int ReportedLab { get; internal set; }
        internal Evidence(int student, int revision, int activity, string name, string content, float time,
            string application, float progress, int lab)
        {
            StudentIndex = student;
            Revision = revision;
            Activity = activity;
            ActivityName = name;
            Content = content;
            CapturedAt = time;
            Application = application;
            Progress = progress;
            Lab = lab;
        }
    }
    public readonly Student[] Students;
    private readonly List<Evidence> evidence = new();
    private readonly List<Evidence> reports = new();
    public IReadOnlyList<Evidence> Reports => reports;
    public IReadOnlyList<Evidence> CapturedScreens => evidence;
    public int Lab { get; private set; } = 1;
    public bool Preparing { get; private set; } = true;
    public bool Ready => Preparing && Array.TrueForAll(Students, s => !s.IsPresent || s.Variant > 0);
    public int AnnouncementVersion { get; private set; }
    public int AnnouncedStudent { get; private set; } = -1;
    public string Announcement { get; private set; } = "";
    public string SpokenAnnouncement { get; private set; } = "";
    public string AnnouncementVoiceKey { get; private set; } = "";
    private readonly HashSet<string> classroomEvents = new();
    private readonly bool[] submittedReports = new bool[LabCount];
    private readonly bool[] attendanceVerified = new bool[LabCount];
    private readonly bool[] phoneChecks = new bool[LabCount];
    public bool LessonReportSubmitted => submittedReports[Lab - 1];
    public int PhonesFoundOnDesks { get; private set; }
    public int PhonesSurrendered { get; private set; }
    public int ScreenIncidentCount
    {
        get { int count = 0; foreach (Evidence report in reports) if (report.Activity != 13) count++; return count; }
    }
    public int ClassroomEventCount => reports.Count - ScreenIncidentCount;
    public int LabReportCount(int lab)
    {
        int count = 0;
        foreach (Evidence report in reports) if (report.ReportedLab == lab) count++;
        return count;
    }
    public int CurrentLabIncidentCount => LabReportCount(Lab);
    public bool CurrentPhoneCheckCompleted => phoneChecks[Lab - 1];
    public int PhoneChecksCompleted
    {
        get { int count = 0; foreach (bool completed in phoneChecks) if (completed) count++; return count; }
    }
    public int SubmittedReports
    {
        get { int count = 0; foreach (bool submitted in submittedReports) if (submitted) count++; return count; }
    }
    public bool AllReportsSubmitted => SubmittedReports == LabCount;
    public string Summary =>
        $"Отчётов: {SubmittedReports}/{LabCount} · журнал проверен: {VerifiedAttendanceLabs}/{LabCount} · " +
        $"замечаний: {reports.Count} (снимки: {ScreenIncidentCount}, события: {ClassroomEventCount}) · " +
        $"телефонов найдено: {PhonesFoundOnDesks}, сдано: {PhonesSurrendered}.";
    public bool SubmitLessonReport(int present, int absent, int incidents)
    {
        if (Preparing)
        {
            Notice = "Сначала начните лабораторную.";
            return false;
        }
        if (submittedReports[Lab - 1])
        {
            Notice = $"Отчёт по лабораторной № {Lab} уже принят.";
            return true;
        }
        int actualPresent = 0, actualIncidents = 0;
        foreach (Student student in Students) if (student.IsPresent) actualPresent++;
        foreach (Evidence report in reports) if (report.ReportedLab == Lab) actualIncidents++;
        bool valid = present == actualPresent && absent == Students.Length - actualPresent && incidents == actualIncidents;
        submittedReports[Lab - 1] = valid;
        Notice = valid ? (SubmittedReports == LabCount
            ? "Все пять отчётов приняты. Лабораторные завершены!"
            : $"Отчёт по ЛР № {Lab} заполнен верно. Сдано отчётов: {SubmittedReports}/{LabCount}.")
            : "Отчёт не принят. Сверьте присутствующих, отсутствующих и замечания за эту лабораторную.";
        return valid;
    }
    public bool HasNextLab => Lab < LabCount;
    public bool CanPrepareNextLab => !Preparing && HasNextLab && LessonReportSubmitted;
    public int PresentCount
    {
        get { int count = 0; foreach (Student student in Students) if (student.IsPresent) count++; return count; }
    }
    public int MissingPhoneCount => PresentCount - TrayPhoneCount;
    public int[] AskMissingPhones()
    {
        var missing = new List<int>();
        var names = new List<string>();
        for (int i = 0; i < Students.Length; i++)
        {
            if (!Students[i].IsPresent || Students[i].PhoneInTray) continue;
            missing.Add(i); names.Add(Students[i].Name);
        }
        if (missing.Count > 0)
        {
            Announcement = "Кто не сдал телефон?";
            SpokenAnnouncement = "Так, кто не сдал телефон?";
            AnnouncementVoiceKey = "phones_question";
            AnnouncedStudent = -1; AnnouncementVersion++;
            Notice = "Не сдали телефоны: " + string.Join(", ", names) + ".";
        }
        else Notice = $"Все телефоны сданы. В коробке: {TrayPhoneCount}.";
        return missing.ToArray();
    }
    public int SubmitMissingPhones()
    {
        int count = 0;
        foreach (Student student in Students)
        {
            if (!student.IsPresent || student.PhoneInTray) continue;
            student.PhoneOnDesk = false; student.PhoneInTray = true; count++;
        }
        PhonesSurrendered += count;
        Notice = count == 0
            ? $"Телефоны уже сданы. В коробке: {TrayPhoneCount}."
            : $"Телефоны сдали: {count}. В коробке: {TrayPhoneCount}.";
        return count;
    }
    public int TrayPhoneCount
    {
        get
        {
            int count = 0;
            foreach (Student student in Students) if (student.PhoneInTray) count++;
            return count;
        }
    }
    public string Notice { get; private set; } = "Отметьте присутствующих во вкладке «Участники».";
    public ClassroomSession(string[] names, bool[] present)
    {
        if (names.Length != present.Length) throw new ArgumentException("Mismatched classroom roster");
        Students = new Student[names.Length];
        for (int i = 0; i < names.Length; i++)
            Students[i] = new Student(names[i], present[i]);
        ResetPhones();
    }
    public (int Unchecked, int Mistakes) AttendanceSummary
    {
        get
        {
            int uncheckedCount = 0, mistakes = 0;
            foreach (Student student in Students)
            {
                if (student.Mark == Attendance.Unchecked) uncheckedCount++;
                else if ((student.Mark == Attendance.Present) != student.IsPresent) mistakes++;
            }
            return (uncheckedCount, mistakes);
        }
    }
    public bool AttendanceComplete => AttendanceSummary == (0, 0);
    public bool CurrentAttendanceVerified => attendanceVerified[Lab - 1];
    public int VerifiedAttendanceLabs
    {
        get { int count = 0; foreach (bool verified in attendanceVerified) if (verified) count++; return count; }
    }
    private bool ValidIndex(int index) => index >= 0 && index < Students.Length;
    public void SetAttendance(int index, Attendance mark)
    {
        if (!ValidIndex(index)) { Notice = "Неверный номер ученика."; return; }
        Students[index].Mark = mark;
        attendanceVerified[Lab - 1] = false;
        Notice = "Отметки изменены. Нажмите «Проверить журнал».";
    }
    public void CycleAttendance(int index)
    {
        if (!ValidIndex(index)) { Notice = "Неверный номер ученика."; return; }
        SetAttendance(index, (Attendance)(((int)Students[index].Mark + 1) % 3));
    }
    public void PrepareNextLab()
    {
        if (Preparing || !HasNextLab) return;
        if (!CanPrepareNextLab)
        {
            Notice = "Сдайте отчёт по текущей лабораторной перед переходом к следующей.";
            return;
        }
        Preparing = true;
        Lab++;
        foreach (Student student in Students)
        {
            student.Mark = Attendance.Unchecked;
            student.HasRemark = false;
            student.Note = null;
            student.NoiseUntil = 0f;
            student.AttentionUntil = 0f;
            student.RollCallUntil = 0f;
            student.Lab = student.Variant = student.ExtraVariants = 0;
        }
        ResetPhones();
        Notice = $"Распределите варианты для лабораторной № {Lab}.";
    }

    public void ToggleVariant(int index)
    {
        var student = Students[index];
        if (!Preparing || !student.IsPresent) return;
        if (student.Variant != 0) { student.Variant = 0; return; }
        int number = 1;
        while (Array.Exists(Students, s => s.Variant == number)) number++;
        student.Variant = number;
    }

    public void AssignInOrder()
    {
        if (!Preparing) return;
        int number = 0;
        foreach (var student in Students)
            if (student.IsPresent) student.Variant = ++number;
    }

    public bool StartNextLab()
    {
        if (!Ready)
        {
            Notice = !Preparing && !HasNextLab ? $"Все {LabCount} лабораторных уже начаты." : "Сначала распределите варианты.";
            return false;
        }
        Preparing = false;
        foreach (var student in Students) student.Lab = Lab;
        Notice = $"Начата лабораторная № {Lab}.";
        return true;
    }
    private void ResetPhones()
    {
        for (int i = 0; i < Students.Length; i++)
        {
            Student student = Students[i];
            student.PhoneOnDesk = student.IsPresent && (i + Lab - 1) % 3 == 0;
            student.PhoneInTray = student.IsPresent && !student.PhoneOnDesk;
        }
    }
    public void RecordTrayCheck()
    {
        phoneChecks[Lab - 1] = true;
        Notice = $"Телефонов в коробке: {TrayPhoneCount}.";
    }
    // Students put their phones away once the teacher walks the room.
    public int CountPhones()
    {
        int count = 0;
        List<string> owners = new();
        foreach (Student student in Students)
        {
            if (!student.PhoneOnDesk) continue;
            student.PhoneOnDesk = false;
            count++;
            owners.Add(student.Name);
        }
        PhonesFoundOnDesks += count;
        Notice = count == 0
            ? "Телефоны убраны. На столах ничего лишнего."
            : $"Телефоны на столах: {count}. Убрали: {string.Join(", ", owners)}.";
        return count;
    }
    public bool CheckAttendance()
    {
        var (uncheckedCount, mistakes) = AttendanceSummary;
        bool valid = uncheckedCount == 0 && mistakes == 0;
        attendanceVerified[Lab - 1] = valid;
        Notice = uncheckedCount > 0 ? $"Не отмечено: {uncheckedCount}. Проверьте все места."
            : mistakes > 0 ? $"Ошибок в журнале: {mistakes}. Сверьте места с Veyon."
            : "Журнал заполнен верно. Присутствующие проверены!";
        return valid;
    }
    public Evidence Capture(int index, int revision, int activity, string name, string content, float time,
        string application = "", float progress = 0f)
    {
        if (Preparing || !ValidIndex(index) || !Students[index].IsPresent || Students[index].Locked) return null;
        // One incident is one activity episode, even if photographed repeatedly.
        foreach (Evidence item in evidence)
            if (item.Lab == Lab && item.StudentIndex == index && item.Revision == revision) return item;
        Evidence captured = new Evidence(index, revision, activity, name, content, time, application, progress, Lab);
        evidence.Add(captured);
        return captured;
    }
    public bool Report(Evidence item)
    {
        if (item == null || !evidence.Contains(item))
        { Notice = "Сначала зафиксируйте экран этого ученика."; return false; }
        if (item.Lab != Lab)
        { Notice = $"Снимок сделан на лабораторной № {item.Lab}. Оформить его можно было только тогда."; return false; }
        if (item.Reported)
        { Notice = "Это нарушение уже оформлено."; return false; }
        if (!IsSuspicious(item.Activity))
        { Notice = "На снимке учебная деятельность. Оснований для замечания нет."; return false; }
        Publish(item);
        return true;
    }
    public static bool IsSuspicious(int activity) => activity >= 5 && activity <= 10 || activity == 12;

    // These are fictional classroom incidents, separate from captured computer screens.
    public bool ReportClassroomEvent(int index, int kind, float time)
    {
        if (!ValidIndex(index)) { Notice = "Неверный номер ученика."; return false; }
        if (!Students[index].IsPresent) { Notice = "Рабочее место пустует — событие нельзя оформить."; return false; }
        if (kind < 0 || kind > 2) { Notice = "Неизвестный тип события."; return false; }
        if (kind == 0 && (index + 1) % 3 == 0)
        { Notice = "У этого ученика нет кофты с капюшоном."; return false; } // matches the avatar's hoodie
        if (!classroomEvents.Add($"{Lab}:{index}:{kind}"))
        { Notice = "Это событие уже оформлено."; return false; }
        string reason = new[] { "Кофта с капюшоном", "Вход не с той ноги", "Шум в кабинете" }[kind];
        var item = new Evidence(index, -1, 13, reason,
            $"Лабораторная № {Lab}\n{Students[index].Name}\n{reason}\nДополнительный вариант назначен.", time, "Событие в кабинете", 0f, Lab);
        Publish(item);
        AddVariant(item);
        return true;
    }
    private void Publish(Evidence item)
    {
        item.Reported = true;
        item.ReportedLab = Lab;
        reports.Add(item);
        submittedReports[Lab - 1] = false;
        Student student = Students[item.StudentIndex];
        student.HasRemark = true;
        student.RemarkCount++;
        Notice = $"{student.Name} · снимок добавлен на доску почёта.";
    }

    public bool ToggleLock(int index)
    {
        var student = Students[index];
        if (!student.CanLock) return false;
        student.Locked = !student.Locked;
        Notice = student.Name + (student.Locked ? " · компьютер заблокирован" : " · компьютер разблокирован");
        return true;
    }

    public bool CanAddVariant(Evidence item) =>
        item != null && item.Reported && item.AssignedVariant == 0 &&
        !Preparing && item.Lab == Lab && reports.Contains(item);

    public bool AddVariant(Evidence item)
    {
        if (!CanAddVariant(item)) return false;
        Student student = Students[item.StudentIndex];
        item.AssignedVariant = student.Variant + Students.Length;
        student.ExtraVariants++;
        student.Variant += Students.Length;
        Notice = $"{student.Name}: замечание оформлено, назначен вариант {student.Variant}.";
        AnnouncedStudent = item.StudentIndex;
        Announcement = $"{student.Name}: {item.ActivityName}. Дополнительный вариант № {student.Variant}.";
        string name = student.Name.Split(' ')[0];
        var (line, key) = RemarkLine(item.Activity, item.ActivityName);
        SpokenAnnouncement = $"{name}, {line} Дополнительный вариант.";
        AnnouncementVoiceKey = key;
        AnnouncementVersion++;
        return true;
    }
    // Short, conversational remarks fit the four-second display better than reading a formal report aloud.
    private static (string Line, string Key) RemarkLine(int activity, string reason)
    {
        switch (activity)
        {
            case 5: return ("работаем самостоятельно.", "ai");
            case 6: return ("почту закрываем.", "mail");
            case 7: return ("готовый код не копируем.", "copy");
            case 8: return ("игру закрываем.", "game");
            case 9: return ("не рисуем, работаем.", "drawing");
            case 10: return ("приступайте к работе.", "idle");
            case 12: return ("лабораторную нужно закончить.", "unfinished");
            case 13:
                if (reason == "Кофта с капюшоном") return ("капюшон снимите.", "hood");
                if (reason == "Вход не с той ноги") return ("с другой ноги надо было.", "wrong_foot");
                if (reason == "Шум в кабинете") return ("потише, пожалуйста.", "noise");
                break;
        }
        return ("продолжаем работать.", "remark");
    }
    // The written remark is attached to one student and is shown only on that student's screen.
    public bool WriteNote(int index, string text)
    {
        if (!ValidIndex(index))
        { Notice = "Неверный номер ученика."; return false; }
        Student student = Students[index];
        if (!student.IsPresent)
        { Notice = "Рабочее место пустует. Писать замечание некому."; return false; }
        if (!student.HasRemark)
        { Notice = "Сначала оформите замечание, затем напишите его словами."; return false; }
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length > NoteLimit) trimmed = trimmed.Substring(0, NoteLimit);
        if (trimmed.Length == 0)
        {
            student.Note = null;
            Notice = $"{student.Name}: замечание снято с экрана.";
            return true;
        }
        student.Note = trimmed;
        Notice = $"{student.Name}: замечание выведено на экран ученика.";
        return true;
    }
}
