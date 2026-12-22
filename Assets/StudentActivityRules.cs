using System;

// Pure rules for choosing a student's workstation activity, independent of Unity.
internal static class StudentActivityRules
{
    internal const int ActivityCount = 13;
    internal const int AttemptSubmit = 11;
    internal const int Unfinished = 12;
    internal const float MinDuration = 22f, MaxDuration = 45f;

    internal static bool IsProductive(int activity) =>
        (activity >= 0 && activity <= 4) || activity == AttemptSubmit;

    internal static bool IsSuspicious(int activity) =>
        (activity >= 5 && activity <= 10) || activity == Unfinished;

    internal static int InitialActivity(int stationNumber)
    {
        int initial = (Math.Max(1, stationNumber) - 1) % ActivityCount;
        return initial == 9 ? 2 : initial;
    }

    internal static int NextActivity(Random random, int current)
    {
        int roll = random.Next(1000);
        // Separate failed submission and unfinished work from productive work and idle time.
        int next;
        if (roll < 815)
        {
            next = random.Next(6);
            if (next == 5) next = AttemptSubmit;
        }
        else
        {
            next = random.Next(5, 12);
            if (next == AttemptSubmit) next = Unfinished;
        }
        if (next == current) next = (current + 1) % 5;
        return next;
    }

    internal static float Duration(Random random) =>
        MinDuration + (float)random.NextDouble() * (MaxDuration - MinDuration);

    internal static int RecoveryActivity(Random random, int current)
    {
        int activity = random.Next(5);
        return activity == current ? (activity + 1) % 5 : activity;
    }
}
