using System;

internal static class Program
{
    private static int assertions;
    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }
    private static ClassroomSession Session() => new ClassroomSession(
        new[] { "Иванов", "Петрова", "Смирнов" }, new[] { true, false, true });
    private static void Main()
    {
        var session = Session();
        session.CheckAttendance();
        Check(session.Notice.Contains("Не отмечено: 3"), "Unchecked roster must not pass");
        for (int i = 0; i < 3; i++) session.CycleAttendance(i);
        session.CheckAttendance();
        Check(session.Notice.Contains("Ошибок в журнале: 1"), "Absent student cannot be marked present");
        session.CycleAttendance(1);
        session.CheckAttendance();
        Check(session.Notice.Contains("верно"), "Correct attendance must pass");
        session.CycleAttendance(1);
        Check(session.Students[1].Mark == ClassroomSession.Attendance.Unchecked, "Attendance cycles back to unchecked");
        Check(!session.Notice.Contains("верно"), "Editing invalidates validation message");

        Check(session.Capture(1, 1, 8, "Игра", "offline", 1) == null, "Absent student has no evidence");
        Check(!session.Report(null), "Report requires evidence");
        for (int activity = 0; activity < 5; activity++)
        {
            var work = session.Capture(0, activity, activity, "Работа", "Учится", 10);
            Check(!session.Report(work), "Productive activity must not be penalized");
        }
        Check(session.Students[0].Variant == 1 && session.Reports.Count == 0, "Rejected reports must not change variants or board");

        var snapshot = session.Capture(0, 10, 8, "Онлайн-игра", "Счёт: 10", 12, "Snake Online", 0.25f);
        var sameIncident = session.Capture(0, 10, 8, "Онлайн-игра", "Счёт: 90", 20, "Snake Online", 0.75f);
        Check(ReferenceEquals(snapshot, sameIncident), "Repeated captures must share an incident");
        Check(snapshot.Content == "Счёт: 10" && snapshot.CapturedAt == 12, "Captured evidence stays frozen");
        Check(session.Report(snapshot), "Suspicious evidence can be reported");
        Check(session.Reports[0].Application == "Snake Online" && session.Reports[0].Progress == 0.25f,
            "Classroom keeps the application and progress from the saved screen");
        Check(session.Students[0].Variant == 4 && session.Students[0].ExtraVariants == 1, "Report assigns next distinct variant");
        Check(!session.Report(sameIncident), "Same incident cannot be reported twice");
        Check(session.Reports.Count == 1 && session.Students[0].ExtraVariants == 1, "Duplicate must not award extra penalties");

        // A later incident remains valid even when it is the same type of activity.
        var later = session.Capture(0, 11, 8, "Онлайн-игра", "Другая игра", 40);
        Check(session.Report(later), "A later activity episode can be reported");
        Check(session.Students[0].Variant == 7, "Each incident advances the assignment");
        Check(!Session().Report(snapshot), "Evidence from another session must be rejected");
        for (int activity = 5; activity <= 10; activity++)
        {
            var item = session.Capture(2, activity, activity, "Нарушение", "Экран", 50);
            Check(session.Report(item), "Every suspicious activity from README must be supported");
        }
        Check(session.Students[2].ExtraVariants == 6, "Penalties belong to the selected student");

        // Phones left on desks can be counted; after the check they are put away.
        var phones = Session();
        Check(phones.CountPhones() == 1, "Phones are counted for present students only");
        Check(phones.Notice.Contains("Телефоны на столах: 1") && phones.Notice.Contains("Иванов"), "Phone check names the owner");
        Check(phones.CountPhones() == 0, "Phones stay away after the check");
        Check(phones.Notice.Contains("убраны"), "Empty phone check is reported");

        // Five labs: each lab keeps its own variant table, earlier reports stay on the board.
        var labs = Session();
        Check(labs.Lab == 1 && labs.Students[0].Lab == 1, "A session starts with the first lab");
        Check(labs.StartNextLab() && labs.Lab == 2, "The teacher can start the second lab");
        var labIncident = labs.Capture(0, 1, 9, "Рисование", "Котик", 5);
        Check(labs.Report(labIncident), "Incidents are reported during any lab");
        Check(labs.Students[0].Variant == 4 && labs.Students[0].ExtraVariants == 1, "Penalties apply to the current lab");
        Check(labs.StartNextLab() && labs.Lab == 3, "The third lab can start");
        Check(labs.Students[0].Variant == 1 && labs.Students[0].ExtraVariants == 0, "A new lab resets its variant table");
        Check(labs.Students[0].Lab == 3 && labs.Reports.Count == 1, "Students follow the lab and the board keeps history");
        Check(labs.StartNextLab() && labs.StartNextLab() && labs.Lab == 5, "All five labs are available");
        Check(!labs.StartNextLab() && labs.Lab == 5, "There is no sixth lab");
        Check(labs.Notice.Contains("5"), "The lab limit is explained");

        // The written remark appears only on the screen of the student it belongs to.
        var written = Session();
        Check(!written.WriteNote(0, "Уберите телефон"), "A remark must be issued before the words are written");
        var noteIncident = written.Capture(0, 5, 8, "Онлайн-игра", "SNAKE", 3, "Snake Online", 0.4f);
        Check(written.Report(noteIncident), "The incident is issued before the note");
        Check(written.WriteNote(0, "  Уберите телефон со стола.  "), "The teacher can write a remark in words");
        Check(written.Students[0].Note == "Уберите телефон со стола.", "The written remark is trimmed");
        Check(written.Students[1].Note == null && written.Students[2].Note == null, "Other students do not get the remark");
        Check(written.WriteNote(0, new string('а', 200)), "A long remark is accepted");
        Check(written.Students[0].Note.Length == ClassroomSession.NoteLimit, "A long remark is trimmed to the limit");
        Check(!written.WriteNote(1, "Телефон"), "An empty workplace has no screen to write on");
        Check(written.WriteNote(0, ""), "An empty remark clears the screen");
        Check(written.Students[0].Note == null, "The cleared remark disappears");
        Check(written.Students[0].ExtraVariants == 1, "The written remark is not another penalty");

        Console.WriteLine($"PASS: {assertions} gameplay assertions (attendance, evidence, penalties, duplicates, five labs, phones, written remarks).");
    }
}
