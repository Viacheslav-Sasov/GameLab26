using System;

internal static class Program
{
    private static int assertions;
    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }
    private static ClassroomSession WaitingSession() => new ClassroomSession(
        new[] { "Иванов", "Петрова", "Смирнов" }, new[] { true, false, true });
    private static ClassroomSession Session()
    {
        var session = WaitingSession();
        session.AssignInOrder();
        Check(session.StartNextLab(), "Start after automatic assignment");
        return session;
    }
    private static bool Advance(ClassroomSession session)
    {
        if (!session.LessonReportSubmitted) SubmitCurrentReport(session);
        session.PrepareNextLab();
        session.AssignInOrder();
        return session.StartNextLab();
    }
    private static void SubmitCurrentReport(ClassroomSession session)
    {
        Check(session.SubmitLessonReport(session.PresentCount, session.Students.Length - session.PresentCount,
            session.CurrentLabIncidentCount), "Correct report is accepted before the next lab");
    }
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
        // Roll-call buttons must never mark a student automatically based on presence.
        var rollCallNames = new string[15];
        var rollCallPresence = new bool[15];
        for (int i = 0; i < 15; i++) { rollCallNames[i] = "Student " + i; rollCallPresence[i] = i < 11; }
        var rollCall = new ClassroomSession(rollCallNames, rollCallPresence);
        rollCall.AssignInOrder(); rollCall.StartNextLab();
        Check(rollCall.AttendanceSummary == (15, 0) && !rollCall.AttendanceComplete, "The full roster begins unchecked");
        for (int i = 0; i < 15; i++) rollCall.SetAttendance(i, ClassroomSession.Attendance.Present);
        Check(rollCall.AttendanceSummary == (0, 4), "Roll call preserves wrong answers for validation");
        for (int i = 11; i < 15; i++) rollCall.SetAttendance(i, ClassroomSession.Attendance.Absent);
        Check(rollCall.AttendanceComplete, "Correct answers for the full roster complete roll call");
        rollCall.CheckAttendance();
        Check(rollCall.Notice.Contains("верно"), "Validated roll call updates journal notice");
        Advance(rollCall);
        Check(rollCall.AttendanceSummary == (15, 0), "Each new lab requires a new roll call");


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
        Check(!session.AddVariant(snapshot) && session.Reports.Count == 0, "Capture alone cannot give a penalty");
        Check(session.Report(snapshot), "Suspicious evidence can be reported");
        Check(session.Students[0].Variant == 1 && session.Students[0].ExtraVariants == 0, "Publication is separate from penalty");
        Check(session.AddVariant(snapshot) && !session.AddVariant(snapshot), "One variant per published incident");
        Check(session.Reports[0].Application == "Snake Online" && session.Reports[0].Progress == 0.25f,
            "Classroom keeps the application and progress from the saved screen");
        Check(session.Students[0].Variant == 4 && session.Students[0].ExtraVariants == 1, "Report assigns next distinct variant");
        Check(!session.Report(sameIncident), "Same incident cannot be reported twice");
        Check(session.Reports.Count == 1 && session.Students[0].ExtraVariants == 1, "Duplicate must not award extra penalties");

        // A later incident remains valid even when it is the same type of activity.
        var later = session.Capture(0, 11, 8, "Онлайн-игра", "Другая игра", 40);
        Check(session.Report(later) && session.AddVariant(later), "A later activity episode can be reported");
        Check(session.Students[0].Variant == 7, "Each incident advances the assignment");
        Check(!Session().Report(snapshot), "Evidence from another session must be rejected");
        for (int activity = 5; activity <= 10; activity++)
        {
            var item = session.Capture(2, activity, activity, "Нарушение", "Экран", 50);
            Check(session.Report(item) && session.AddVariant(item), "Every suspicious activity from README must be supported");
        }
        Check(session.Students[2].ExtraVariants == 6, "Penalties belong to the selected student");

        var locks = Session();
        for (int i = 1; i <= 3; i++)
        {
            Check(!locks.ToggleLock(0), "Cannot lock before the third report");
            var incident = locks.Capture(0, i, 9, "Баловство", "", i);
            Check(locks.Report(incident) && !locks.Report(incident), "Only distinct reports count");
            Check(locks.Students[0].RemarkCount == i && !locks.Students[0].Locked, "Locking is manual");
        }
        Check(locks.ToggleLock(0) && locks.Students[0].Locked, "Three reports unlock the teacher control");
        Check(!locks.ToggleLock(1) && !locks.ToggleLock(2), "Other students are unaffected");
        Check(locks.Capture(0, 4, 9, "", "", 4) == null, "No evidence during lock");
        SubmitCurrentReport(locks);
        locks.PrepareNextLab();
        locks.AssignInOrder();
        Check(locks.StartNextLab() && locks.Students[0].Locked, "Lock persists across labs");
        Check(locks.ToggleLock(0) && !locks.Students[0].Locked, "Teacher can unlock");
        Check(locks.Capture(0, 5, 0, "", "", 5) != null, "Capture resumes after unlocking");

        // Phones left on desks can be counted; after the check they are put away.
        var phones = Session();
        Check(phones.TrayPhoneCount == 1, "Only surrendered phones from present students are in the tray");
        Check(!phones.Students[1].PhoneInTray, "An absent student cannot surrender a phone");
        phones.RecordTrayCheck();
        Check(phones.Notice.Contains("Телефонов в коробке: 1"), "Tray check reports the actual count");
        Check(phones.CountPhones() == 1, "Phones are counted for present students only");
        Check(phones.Notice.Contains("Телефоны на столах: 1") && phones.Notice.Contains("Иванов"), "Phone check names the owner");
        Check(phones.CountPhones() == 0, "Phones stay away after the check");
        Check(phones.Notice.Contains("убраны"), "Empty phone check is reported");
        Check(phones.TrayPhoneCount == 1, "Clearing desks cannot magically put phones in the tray");
        Check(phones.MissingPhoneCount == 1, "Absent students are excluded from the missing phone count");
        int[] missingPhones = phones.AskMissingPhones();
        Check(missingPhones.Length == 1 && missingPhones[0] == 0, "A student who hid a phone can still admit it");
        Check(phones.TrayPhoneCount == 1, "Asking alone does not surrender a phone");
        Check(phones.Notice.Contains("Иванов") && phones.Announcement.Contains("Кто не сдал"), "Question identifies missing owners and displays the announcement");
        Check(phones.SubmitMissingPhones() == 1 && phones.TrayPhoneCount == 2, "Surrender transfers the phone into the tray");
        Check(phones.MissingPhoneCount == 0 && phones.AskMissingPhones().Length == 0 && phones.Notice.Contains("Все телефоны сданы"),
            "No absent student is asked for a phone and the empty list is reported");
        Check(phones.SubmitMissingPhones() == 0 && phones.Notice.Contains("уже сданы"), "Surrender cannot duplicate phones");

        Check(Advance(phones) && phones.TrayPhoneCount == 1 && phones.Students[0].PhoneInTray,
            "Students surrender phones again at the start of each lab");

        // Five labs: each lab keeps its own variant table, earlier reports stay on the board.
        var labs = WaitingSession();
        Check(labs.Preparing && labs.Lab == 1 && !labs.StartNextLab(), "No auto-start");
        Check(!labs.SubmitLessonReport(2, 1, 0) && labs.SubmittedReports == 0, "A lab must start before its report can be accepted");
        Check(labs.Capture(0, 1, 9, "test", "", 0) == null, "No incidents while waiting");
        labs.ToggleVariant(2);
        labs.ToggleVariant(1);
        Check(!labs.StartNextLab() && labs.Students[1].Variant == 0, "Skip absent and block incomplete rows");
        labs.ToggleVariant(0);
        labs.ToggleVariant(2);
        Check(!labs.Ready, "Clearing a row disables start");
        labs.ToggleVariant(2);
        Check(labs.StartNextLab() && labs.Students[0].Variant == 2 && labs.Students[2].Variant == 1, "Manual order and freed numbers");
        labs.AssignInOrder();
        Check(labs.Students[0].Variant == 2 && !labs.StartNextLab(), "Lock assignments during lab");
        labs.PrepareNextLab();
        Check(labs.Lab == 1 && !labs.Preparing && !labs.CanPrepareNextLab, "Cannot skip an unfinished report");
        SubmitCurrentReport(labs);
        Check(labs.CanPrepareNextLab, "A submitted report unlocks the next lab");
        labs.PrepareNextLab();
        Check(!labs.StartNextLab() && labs.Students[0].Variant == 0, "Reassign before every lab");
        labs.AssignInOrder();
        Check(labs.StartNextLab() && labs.Lab == 2, "The teacher can start the second lab");
        var labIncident = labs.Capture(0, 1, 9, "Рисование", "Котик", 5);
        Check(labs.Report(labIncident) && labs.AddVariant(labIncident), "Incidents are reported during any lab");
        Check(labs.Students[0].Variant == 4 && labs.Students[0].ExtraVariants == 1, "Penalties apply to the current lab");
        var old = labs.Capture(2, 2, 9, "test", "", 6);
        Check(labs.Report(old), "Publish without penalty");
        SubmitCurrentReport(labs);
        labs.PrepareNextLab();
        labs.AssignInOrder();
        Check(labs.StartNextLab() && labs.Lab == 3, "The third lab can start");
        Check(!labs.AddVariant(old), "No previous lab penalties");
        Check(labs.Students[0].Variant == 1 && labs.Students[0].ExtraVariants == 0, "A new lab resets its variant table");
        Check(labs.Students[0].Lab == 3 && labs.Reports.Count == 2, "Students follow the lab and the board keeps history");
        for (int n = 4; n <= 5; n++)
        {
            SubmitCurrentReport(labs);
            labs.PrepareNextLab();
            labs.AssignInOrder();
            Check(labs.StartNextLab() && labs.Lab == n, "All five labs are available");
        }
        Check(!labs.StartNextLab() && labs.Lab == 5, "There is no sixth lab");
        Check(labs.Notice.Contains("5"), "The lab limit is explained");

        // The written remark appears only on the screen of the student it belongs to.
        var written = Session();
        Check(!written.WriteNote(0, "Уберите телефон"), "A remark must be issued before the words are written");
        var noteIncident = written.Capture(0, 5, 8, "Онлайн-игра", "SNAKE", 3, "Snake Online", 0.4f);
        Check(written.Report(noteIncident) && written.AddVariant(noteIncident), "The incident is issued before the note");
        Check(written.WriteNote(0, "  Уберите телефон со стола.  "), "The teacher can write a remark in words");
        Check(written.Students[0].Note == "Уберите телефон со стола.", "The written remark is trimmed");
        Check(written.Students[1].Note == null && written.Students[2].Note == null, "Other students do not get the remark");
        Check(written.WriteNote(0, new string('а', 200)), "A long remark is accepted");
        Check(written.Students[0].Note.Length == ClassroomSession.NoteLimit, "A long remark is trimmed to the limit");
        Check(!written.WriteNote(1, "Телефон"), "An empty workplace has no screen to write on");
        Check(written.WriteNote(0, ""), "An empty remark clears the screen");
        Check(written.Students[0].Note == null, "The cleared remark disappears");
        Check(written.Students[0].ExtraVariants == 1, "The written remark is not another penalty");

        // Every README classroom incident is actionable; absences and duplicates do not award penalties.
        var events = Session();
        Check(events.ReportClassroomEvent(0, 0, 5), "Hoodie incident can be reported");
        Check(!events.ReportClassroomEvent(0, 0, 6) && events.Notice.Contains("уже оформлено"), "Duplicate incident is rejected with an explanation");
        Check(!events.ReportClassroomEvent(1, 1, 6) && events.Notice.Contains("пустует"), "An absent student cannot enter");
        Check(!events.ReportClassroomEvent(2, 0, 7) && events.Notice.Contains("капюшон"), "A student wearing a sweatshirt cannot be penalized for a hoodie");
        Check(!events.ReportClassroomEvent(-1, 0, 7) && events.Notice.Contains("Неверный"), "Invalid event index is rejected");
        Check(!events.ReportClassroomEvent(0, 99, 7) && events.Notice.Contains("тип события"), "Unknown event kind is rejected");
        Check(events.ReportClassroomEvent(0, 1, 8), "Wrong-foot incident can be reported");
        Check(events.ReportClassroomEvent(2, 2, 9), "Noise incident can be reported");
        Check(events.Reports.Count == 3 && events.Students[0].ExtraVariants == 2 && events.Students[2].ExtraVariants == 1,
            "Classroom incidents appear on the board and assign variants");
        Check(events.AnnouncementVersion == 3 && events.AnnouncedStudent == 2 && events.Announcement.Contains("Шум", StringComparison.OrdinalIgnoreCase),
            "A public announcement identifies the student and the incident");
        Check(!events.Report(events.Capture(0, 20, 11, "Попытка сдачи", "Ошибка загрузки", 10)), "A submission attempt is legitimate work");
        Check(events.Report(events.Capture(0, 21, 12, "Невыполнение", "0%", 11)), "Unfinished lab can be reported");
        Check(!events.SubmitLessonReport(1, 2, 4), "Incorrect paperwork is rejected");
        Check(events.SubmitLessonReport(2, 1, 4) && events.LessonReportSubmitted, "Correct paperwork is accepted");
        Check(events.SubmitLessonReport(0, 0, 0) && events.LessonReportSubmitted && events.SubmittedReports == 1 &&
              events.Notice.Contains("уже принят"), "Accepted report cannot be revoked by a wrong repeated submission");
        Check(Advance(events) && events.SubmittedReports == 1 && !events.LessonReportSubmitted,
            "Paperwork is independent for each lab");
        Check(events.ReportClassroomEvent(0, 0, 13), "A classroom incident may recur in a new lab");
        Check(events.SubmitLessonReport(2, 1, 1) && events.SubmittedReports == 2, "Only reports from the current lab are counted");
        Check(events.ReportClassroomEvent(0, 2, 14) && !events.LessonReportSubmitted, "A later incident invalidates outdated paperwork");

        // The IDE appends real source text and distinguishes an abrupt paste from normal typing.
        for (int lab = 1; lab <= 5; lab++)
        {
            string early = StudentCode.Build(lab, 4, false, 0f);
            string middle = StudentCode.Build(lab, 4, false, .45f);
            string complete = StudentCode.Build(lab, 4, false, 1f);
            Check(middle.StartsWith(early, StringComparison.Ordinal) && complete.StartsWith(middle, StringComparison.Ordinal),
                "Code is progressively appended, not replaced");
            Check(complete.EndsWith("}", StringComparison.Ordinal) && complete.Contains("вариант 4"), "Complete code matches the lab and variant");
            Check(StudentCode.Build(lab, 4, true, .17f).Length < early.Length &&
                StudentCode.Build(lab, 4, true, .18f) == complete, "Copied solution appears all at once");
        }
        for (int lab = 1; lab <= 5; lab++)
        {
            string first = StudentCode.Build(lab, 1, false, 1f);
            string second = StudentCode.Build(lab, 2, false, 1f);
            Check(first.Substring(first.IndexOf('\n') + 1) != second.Substring(second.IndexOf('\n') + 1),
                "Program body depends on the variant for lab " + lab);
        }
        string colored = StudentCode.Highlight("int n = 42; // string example\nConsole.WriteLine(\"int 2\");");
        Check(colored.Contains("<color=#9CAFFF>int</color>") && colored.Contains("<color=#B7D998>42</color>"), "Keywords and literals receive distinct syntax colors");
        Check(colored.Contains("<color=#83A879>// string example</color>") && colored.Contains("<color=#F2B98D>\"int 2\"</color>"), "Comments and strings are kept intact");
        Check(colored.Contains("<color=#70D2C3>Console</color>") && colored.Contains("<color=#E3D795>WriteLine</color>"), "Types and methods are highlighted");
        string blockCommented = StudentCode.Highlight("int a = 1; /* string int 5\nConsole.WriteLine */ int b = 2;");
        Check(blockCommented.Contains("<color=#83A879>/* string int 5\nConsole.WriteLine */</color>") &&
              blockCommented.Contains("<color=#B7D998>2</color>") && !blockCommented.Contains("<color=#F2B98D>"),
            "Multi-line comments stay intact and do not color keywords inside");
        string unterminated = StudentCode.Highlight("int x = 3; /* открытый комментарий");
        Check(unterminated.Contains("<color=#83A879>/* открытый комментарий</color>"), "Unterminated block comment reaches the end safely");
        string expanded = StudentCode.Highlight("var items = new List<string>();\ntry { switch (items.Count) { case 0: break; default: throw new Exception(); } } finally { }");
        Check(expanded.Contains("<color=#70D2C3>List</color>") && expanded.Contains("<color=#70D2C3>Exception</color>"),
            "Common collection and framework types are highlighted");
        Check(expanded.Contains("<color=#9CAFFF>switch</color>") && expanded.Contains("<color=#9CAFFF>case</color>") &&
              expanded.Contains("<color=#9CAFFF>break</color>") && expanded.Contains("<color=#9CAFFF>throw</color>"),
            "Additional C# keywords are highlighted");
        Check(StudentCode.Status(0, 1f) == "Сборка успешна" && StudentCode.Status(7, .2f) == "Код вставлен из буфера", "Editor status reflects the activity");
        Check(StudentCode.Status(7, .5f) == "Код вставлен из буфера" && StudentCode.Status(7, .94f) == "Сборка успешна",
            "Copied code finishes with a successful build status");
        var fullRoster = new ClassroomSession(new[] {"1","2","3","4","5","6","7","8","9","10","11","12","13"},
            new[] {true,true,true,false,true,true,true,true,true,true,false,true,true});
        var firstSchedule = new ClassroomEventPlan(fullRoster, 11);
        var secondSchedule = new ClassroomEventPlan(fullRoster, 27);
        var profiles = new System.Collections.Generic.HashSet<string>();
        bool differs = false;
        for (int lab = 1; lab <= 5; lab++)
        {
            var list = firstSchedule.ForLab(lab);
            int[] kinds = new int[3];
            float previousTime = -100;
            var seen = new System.Collections.Generic.HashSet<(int,int)>();
            foreach (var incident in list)
            {
                kinds[incident.Kind]++;
                Check(fullRoster.Students[incident.Student].IsPresent, "Incidents only target present students");
                Check(incident.Kind != 0 || (incident.Student+1)%3!=0, "Hoodie incident matches clothing");
                Check(seen.Add((incident.Kind,incident.Student)), "No duplicate incident for same student and kind");
                Check(incident.At-previousTime>=18, "Events do not overlap");
                previousTime=incident.At;
            }
            Check(profiles.Add(string.Join(",",kinds)), "Each lesson has a distinct event profile");
            var alternative=secondSchedule.ForLab(lab);
            differs |= alternative.Count != list.Count || alternative[0].At != list[0].At || alternative[0].Student != list[0].Student;
        }
        Check(differs,"A different session seed changes schedule");
        bool rejectedLow=false, rejectedHigh=false;
        try{firstSchedule.ForLab(0);}catch(ArgumentOutOfRangeException){rejectedLow=true;}
        try{firstSchedule.ForLab(ClassroomSession.LabCount+1);}catch(ArgumentOutOfRangeException){rejectedHigh=true;}
        Check(rejectedLow && rejectedHigh,"Event plan rejects lab numbers outside the schedule");
        var calc = new DesktopCalculator();
        foreach(string key in new[]{"1","2","+","5","="})calc.Press(key);
        Check(calc.Display=="17","Calculator adds");
        foreach(string key in new[]{"×","3","="})calc.Press(key);
        Check(calc.Display=="51","Calculator chains");
        foreach(string key in new[]{"÷","0","="})calc.Press(key);
        Check(calc.Display=="Ошибка","Calculator handles division by zero");
        foreach(string key in new[]{"C","2",".","5","−","1","="})calc.Press(key);
        Check(calc.Display=="1.5","Calculator parses decimals");
        calc.Press("=");
        Check(calc.Display=="0.5","Repeated equals repeats the last operation");
        calc.Press("C");
        foreach(string key in new[]{"5","+","3","=","=","="})calc.Press(key);
        Check(calc.Display=="14","Repeated addition accumulates the last operand");
        foreach(string key in new[]{"×","2","=","="})calc.Press(key);
        Check(calc.Display=="56","Repeated equals works for a new chained operation");
        calc.Press("7"); calc.Press("=");
        Check(calc.Display=="7","Typing a new number clears repeated-equals memory");
        var archive = Session();
        var shot = archive.Capture(0, 1, 5, "ИИ", "test", 1);
        Check(archive.CapturedScreens.Count==1 && archive.CapturedScreens[0]==shot,"Archive includes unreported evidence");
        archive.Report(shot);
        Check(archive.CapturedScreens.Count==1 && archive.CapturedScreens[0].Reported,"Archive preserves status without duplicate");
        // Invalid student numbers must not crash or silently change the session.
        var guarded = Session();
        guarded.SetAttendance(-1, ClassroomSession.Attendance.Present);
        guarded.SetAttendance(99, ClassroomSession.Attendance.Absent);
        guarded.CycleAttendance(42);
        Check(guarded.AttendanceSummary == (3, 0) && guarded.Notice.Contains("Неверный"), "Invalid student numbers are rejected safely");
        Check(guarded.Capture(-1, 1, 5, "ИИ", "", 1) == null && guarded.Capture(3, 1, 5, "ИИ", "", 1) == null,
            "Invalid capture targets return no evidence");
        Check(!guarded.WriteNote(-5, "Текст") && !guarded.WriteNote(15, "Текст") && guarded.Notice.Contains("Неверный"),
            "Invalid note targets are rejected");

        // Written remarks belong to one lab and are cleared on the student's screen when a new lab starts.
        var remarkLab = Session();
        Check(remarkLab.Report(remarkLab.Capture(0, 1, 5, "ИИ", "ответ", 2)), "Remark for new-lab reset can be issued");
        Check(remarkLab.WriteNote(0, "Не списываем"), "Note before new lab is saved");
        Check(Advance(remarkLab), "Next lab starts after a written remark");
        Check(!remarkLab.Students[0].HasRemark && remarkLab.Students[0].Note == null,
            "A new lab clears the written remark and allows a fresh remark only after a new violation");
        Check(remarkLab.Reports.Count == 1, "The board keeps the previous lab's remark");
        Check(!remarkLab.WriteNote(0, "Без нового замечания"), "A remark from the previous lab cannot be reused");

        // Attendance is considered verified only after an error-free check; any edit invalidates it.
        var verified = new ClassroomSession(new[] { "Иванов", "Петрова" }, new[] { true, false });
        verified.AssignInOrder(); verified.StartNextLab();
        Check(!verified.CurrentAttendanceVerified && verified.VerifiedAttendanceLabs == 0, "Fresh journal is not verified");
        verified.SetAttendance(0, ClassroomSession.Attendance.Present);
        Check(!verified.CheckAttendance() && !verified.CurrentAttendanceVerified, "Incomplete journal is not verified");
        verified.SetAttendance(1, ClassroomSession.Attendance.Absent);
        Check(verified.CheckAttendance() && verified.CurrentAttendanceVerified && verified.VerifiedAttendanceLabs == 1,
            "Error-free journal becomes verified");
        verified.SetAttendance(1, ClassroomSession.Attendance.Present);
        Check(!verified.CurrentAttendanceVerified, "Editing an attendance mark invalidates verification");
        verified.SetAttendance(1, ClassroomSession.Attendance.Absent);
        verified.CheckAttendance();
        Check(Advance(verified) && !verified.CurrentAttendanceVerified && verified.VerifiedAttendanceLabs == 1,
            "Verification is tracked per lab and history is kept");

        // Evidence belongs to the lab in which it was captured and cannot be used to penalize a later lab.
        var stale = Session();
        var oldShot = stale.Capture(0, 50, 8, "Онлайн-игра", "SNAKE", 5);
        Check(oldShot != null && oldShot.Lab == 1, "Evidence remembers its lab");
        Check(Advance(stale), "Second lab starts after capturing evidence");
        Check(!stale.Report(oldShot) && stale.Reports.Count == 0 && stale.Students[0].ExtraVariants == 0 &&
              stale.Notice.Contains("лаборатор"), "Evidence from a previous lab cannot be reported in the new lab");
        var freshShot = stale.Capture(0, 51, 8, "Онлайн-игра", "SNAKE", 9);
        Check(freshShot != null && freshShot.Lab == 2 && stale.Report(freshShot), "Fresh evidence in the current lab is reportable");

        // The session keeps an auditable summary of actions rather than losing them in UI text.
        var stats = Session();
        stats.RecordTrayCheck();
        Check(stats.CurrentPhoneCheckCompleted && stats.PhoneChecksCompleted == 1, "Tray flyover marks the current lab as checked");
        Check(stats.Report(stats.Capture(0, 70, 8, "Онлайн-игра", "SNAKE", 1)), "Stats session reports a screen incident");
        Check(stats.ReportClassroomEvent(0, 1, 2), "Stats session reports a classroom incident");
        Check(stats.ScreenIncidentCount == 1 && stats.ClassroomEventCount == 1 &&
              stats.CurrentLabIncidentCount == 2 && stats.LabReportCount(1) == 2 && stats.LabReportCount(2) == 0,
            "Incident statistics are separated by source and lab");
        Check(stats.CountPhones() == 1 && stats.PhonesFoundOnDesks == 1, "Found desk phones are counted");
        Check(stats.SubmitMissingPhones() == 1 && stats.PhonesSurrendered == 1, "Surrendered phones are counted");
        Check(Advance(stats) && !stats.CurrentPhoneCheckCompleted && stats.PhoneChecksCompleted == 1 &&
              stats.CurrentLabIncidentCount == 0 && stats.ScreenIncidentCount == 1,
            "Per-lab statistics follow the new lab while totals keep history");

        // The final summary is built from the same state that drives the journal UI.
        var finals = Session();
        for (int lab = 1; lab <= ClassroomSession.LabCount; lab++)
        {
            if (lab > 1) Check(Advance(finals), "Each next lab can be started for the final report");
            Check(!finals.AllReportsSubmitted, "Victory cannot occur before the current report is accepted");
            if (lab == ClassroomSession.LabCount)
                Check(!finals.SubmitLessonReport(2, 1, 1) && !finals.AllReportsSubmitted, "An incorrect final report does not unlock victory");
            Check(finals.SubmitLessonReport(2, 1, 0), "Empty lab paperwork is accepted with correct counts");
        }
        Check(finals.AllReportsSubmitted && finals.SubmittedReports == 5, "All five reports can be completed");
        Check(finals.Summary.Contains("Отчётов: 5/5") && finals.Summary.Contains("журнал проверен: 0/5") &&
              finals.Summary.Contains("замечаний: 0") && finals.Summary.Contains("телефонов найдено: 0"),
            "Lesson summary reports paperwork, attendance, remarks and phones");
        var summary = Session();
        summary.Report(summary.Capture(0, 80, 8, "Онлайн-игра", "SNAKE", 1));
        summary.ReportClassroomEvent(0, 1, 2);
        summary.RecordTrayCheck();
        Check(summary.Summary.Contains("Отчётов: 0/5") && summary.Summary.Contains("(снимки: 1, события: 1)") &&
              summary.Summary.Contains("журнал проверен: 0/5") && summary.Summary.Contains("телефонов найдено: 0"),
            "Lesson summary reflects mixed incident sources");

        // Old noise, attention and roll-call cues must not leak into the next lesson.
        var timers = Session();
        timers.Students[0].NoiseUntil = 12f;
        timers.Students[0].AttentionUntil = 14f;
        timers.Students[0].RollCallUntil = 16f;
        Check(Advance(timers), "Next lab starts with reset cue timers");
        Check(timers.Students[0].NoiseUntil == 0f && timers.Students[0].AttentionUntil == 0f &&
              timers.Students[0].RollCallUntil == 0f, "A new lab clears transient student cues");

        // Student activity selection is pure and testable outside Unity.
        var activityRandom = new Random(12345);
        var seenActivities = new bool[StudentActivityRules.ActivityCount];
        int studentActivity = StudentActivityRules.InitialActivity(1);
        Check(StudentActivityRules.InitialActivity(10) == 2 && StudentActivityRules.InitialActivity(11) == 10 &&
              StudentActivityRules.InitialActivity(12) == 11 && StudentActivityRules.InitialActivity(13) == 12,
            "Initial station activity follows the old workstation mapping");
        for (int step = 0; step < 5000; step++)
        {
            int nextActivity = StudentActivityRules.NextActivity(activityRandom, studentActivity);
            Check(nextActivity >= 0 && nextActivity < StudentActivityRules.ActivityCount && nextActivity != studentActivity,
                "Activity selection stays in range and changes every time");
            seenActivities[nextActivity] = true;
            studentActivity = nextActivity;
        }
        Check(Array.TrueForAll(seenActivities, value => value), "All student activities are reachable");
        for (int kind = 0; kind < StudentActivityRules.ActivityCount; kind++)
            Check(StudentActivityRules.IsSuspicious(kind) == ClassroomSession.IsSuspicious(kind),
                "Activity rules agree with classroom suspicion checks for kind " + kind);
        Check(StudentActivityRules.IsProductive(0) && StudentActivityRules.IsProductive(11) &&
              !StudentActivityRules.IsProductive(5) && !StudentActivityRules.IsProductive(12) &&
              StudentActivityRules.IsSuspicious(5) && StudentActivityRules.IsSuspicious(12) &&
              !StudentActivityRules.IsSuspicious(11),
            "Productive and suspicious activities are classified consistently");
        var durationRandom = new Random(77);
        float minDuration = float.MaxValue, maxDuration = float.MinValue;
        for (int step = 0; step < 1000; step++)
        {
            float duration = StudentActivityRules.Duration(durationRandom);
            Check(duration >= StudentActivityRules.MinDuration && duration <= StudentActivityRules.MaxDuration,
                "Activity duration stays within the configured interval");
            if (duration < minDuration) minDuration = duration;
            if (duration > maxDuration) maxDuration = duration;
        }
        Check(minDuration < 24f && maxDuration > 43f && maxDuration - minDuration > 18f,
            "Activity durations vary across the whole interval");
        Check(Math.Abs(StudentActivityRules.Duration(new Random(5)) - StudentActivityRules.Duration(new Random(5))) < 0.0001f,
            "Activity duration is deterministic for the same random seed");
        var recoveryRandom = new Random(9);
        for (int current = -1; current < StudentActivityRules.ActivityCount; current++)
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int recovered = StudentActivityRules.RecoveryActivity(recoveryRandom, current);
                Check(recovered >= 0 && recovered <= 4 && recovered != current &&
                      StudentActivityRules.IsProductive(recovered),
                    "A penalized student returns to productive work different from the current activity");
            }

        Console.WriteLine($"PASS: {assertions} gameplay assertions (attendance, evidence, penalties, five labs, phones, classroom events, paperwork, code editor, random events, desktop apps).");
    }
}
