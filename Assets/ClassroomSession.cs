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
        public readonly int BaseVariant;
        public Attendance Mark;
        public int ExtraVariants;
        public int Variant;
        public int Lab;
        public bool PhoneOnDesk;
        public bool HasRemark;
        public string Note;
        public Student(string name, bool present, int variant)
        { Name = name; IsPresent = present; BaseVariant = Variant = variant; Lab = 1; }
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
        public bool Reported { get; internal set; }
        internal Evidence(int student, int revision, int activity, string name, string content, float time, string application, float progress)
        {
            StudentIndex = student;
            Revision = revision;
            Activity = activity;
            ActivityName = name;
            Content = content;
            CapturedAt = time;
            Application = application;
            Progress = progress;
        }
    }
    public readonly Student[] Students;
    private readonly List<Evidence> evidence = new();
    private readonly List<Evidence> reports = new();
    public IReadOnlyList<Evidence> Reports => reports;
    public int Lab { get; private set; } = 1;
    public bool HasNextLab => Lab < LabCount;
    public string Notice { get; private set; } = "Отметьте присутствующих во вкладке «Участники».";
    public ClassroomSession(string[] names, bool[] present)
    {
        if (names.Length != present.Length) throw new ArgumentException("Mismatched classroom roster");
        Students = new Student[names.Length];
        for (int i = 0; i < names.Length; i++)
            Students[i] = new Student(names[i], present[i], i + 1) { PhoneOnDesk = present[i] && i % 3 == 0 };
    }
    public void CycleAttendance(int index)
    {
        Students[index].Mark = (Attendance)(((int)Students[index].Mark + 1) % 3);
        Notice = "Отметки изменены. Нажмите «Проверить журнал».";
    }
    // Each of the five labs has its own variant table; the board keeps earlier reports.
    public bool StartNextLab()
    {
        if (!HasNextLab)
        {
            Notice = $"Все {LabCount} лабораторных уже начаты.";
            return false;
        }
        Lab++;
        foreach (Student student in Students)
        {
            student.Lab = Lab;
            student.Variant = student.BaseVariant;
            student.ExtraVariants = 0;
        }
        Notice = $"Начата лабораторная № {Lab}. Варианты обновлены.";
        return true;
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
        Notice = count == 0
            ? "Телефоны убраны. На столах ничего лишнего."
            : $"Телефоны на столах: {count}. Убрали: {string.Join(", ", owners)}.";
        return count;
    }
    public void CheckAttendance()
    {
        int uncheckedCount = 0, mistakes = 0;
        foreach (Student student in Students)
        {
            if (student.Mark == Attendance.Unchecked) uncheckedCount++;
            else if ((student.Mark == Attendance.Present) != student.IsPresent) mistakes++;
        }
        Notice = uncheckedCount > 0 ? $"Не отмечено: {uncheckedCount}. Проверьте все места."
            : mistakes > 0 ? $"Ошибок в журнале: {mistakes}. Сверьте места с Veyon."
            : "Журнал заполнен верно. Присутствующие проверены!";
    }
    public Evidence Capture(int index, int revision, int activity, string name, string content, float time,
        string application = "", float progress = 0f)
    {
        if (!Students[index].IsPresent) return null;
        // One incident is one activity episode, even if photographed repeatedly.
        foreach (Evidence item in evidence)
            if (item.StudentIndex == index && item.Revision == revision) return item;
        Evidence captured = new Evidence(index, revision, activity, name, content, time, application, progress);
        evidence.Add(captured);
        return captured;
    }
    public bool Report(Evidence item)
    {
        if (item == null || !evidence.Contains(item))
        { Notice = "Сначала зафиксируйте экран этого ученика."; return false; }
        if (item.Reported)
        { Notice = "Это нарушение уже оформлено."; return false; }
        if (item.Activity < 5 || item.Activity > 10)
        { Notice = "На снимке учебная деятельность. Оснований для замечания нет."; return false; }
        item.Reported = true;
        reports.Add(item);
        Student student = Students[item.StudentIndex];
        student.HasRemark = true;
        student.ExtraVariants++;
        student.Variant += Students.Length;
        Notice = $"{student.Name}: замечание оформлено, назначен вариант {student.Variant}.";
        return true;
    }
    // The written remark is attached to one student and is shown only on that student's screen.
    public bool WriteNote(int index, string text)
    {
        if (index < 0 || index >= Students.Length) return false;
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
