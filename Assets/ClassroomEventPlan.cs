using System;
using System.Collections.Generic;

// Generates all five lesson schedules at session start. Profiles are shuffled, so no
// two lessons have the same mix; the individual targets and timings are randomized.
internal sealed class ClassroomEventPlan
{
    internal readonly struct Incident
    {
        public readonly int Kind, Student;
        public readonly float At;
        public Incident(int kind, int student, float at) { Kind = kind; Student = student; At = at; }
    }

    private readonly Incident[][] lessons;
    public ClassroomEventPlan(ClassroomSession session, int seed)
    {
        var random = new Random(seed);
        int[][] profiles =
        {
            new[] { 1, 0, 2 },
            new[] { 0, 2, 2 },
            new[] { 1, 0, 2, 2 },
            new[] { 2, 2 },
            new[] { 1, 0, 0, 2, 2 }
        };
        for (int i = profiles.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (profiles[i], profiles[j]) = (profiles[j], profiles[i]);
        }
        lessons = new Incident[ClassroomSession.LabCount][];
        for (int lesson = 0; lesson < lessons.Length; lesson++)
        {
            var list = new List<Incident>();
            var used = new HashSet<(int, int)>();
            float at = 4 + random.Next(5);
            foreach (int kind in profiles[lesson])
            {
                var eligible = new List<int>();
                for (int i = 0; i < session.Students.Length; i++)
                    if (session.Students[i].IsPresent && (kind != 0 || (i + 1) % 3 != 0) && !used.Contains((kind,i)))
                        eligible.Add(i);
                if (eligible.Count == 0) continue;
                int student = eligible[random.Next(eligible.Count)];
                used.Add((kind,student));
                list.Add(new Incident(kind,student,at));
                at += 18 + random.Next(10);
            }
            lessons[lesson] = list.ToArray();
        }
    }
    public IReadOnlyList<Incident> ForLab(int lab)
    {
        if (lab < 1 || lab > lessons.Length)
            throw new ArgumentOutOfRangeException(nameof(lab), lab, $"Лабораторная должна быть в диапазоне 1–{lessons.Length}.");
        return lessons[lab - 1];
    }
}
