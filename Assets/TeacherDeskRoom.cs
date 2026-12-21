using UnityEngine;

internal static class TeacherDeskRoom
{
    private const float ModelScale = 0.16f;
    private static readonly Vector3 ModelOrigin = new Vector3(0.18888f, -0.32f, 2.5392f);

    private struct MonitorSpec
    {
        public readonly float X, Y, Z;
        public readonly float NX, NY, NZ;
        public readonly float Width, Height;
        public readonly float SeatX, SeatY, SeatZ;

        public MonitorSpec(float x, float y, float z, float nx, float ny, float nz, float width, float height,
            float seatX, float seatY, float seatZ)
        {
            X = x; Y = y; Z = z;
            NX = nx; NY = ny; NZ = nz;
            Width = width; Height = height;
            SeatX = seatX; SeatY = seatY; SeatZ = seatZ;
        }
    }

    // Screen planes and matching student seats of the 13 student computers in the Blender
    // classroom model (10 places along the walls + 3 places at the central table), in Blender space.
    private static readonly MonitorSpec[] StudentMonitors =
    {
        new MonitorSpec(21.11f, -17.96f, 9.13f, 0f, 1f, 0f, 4.59f, 2.80f, 21.54f, -12.95f, 5.62f),
        new MonitorSpec(-7.34f, 22.94f, 9.13f, 0f, -1f, 0f, 4.59f, 2.80f, -7.77f, 17.92f, 5.62f),
        new MonitorSpec(1.77f, 24.59f, 9.13f, 0f, -1f, 0f, 4.59f, 2.80f, 1.34f, 19.57f, 5.62f),
        new MonitorSpec(10.43f, 24.59f, 9.13f, 0f, -1f, 0f, 4.59f, 2.80f, 10.00f, 19.57f, 5.62f),
        new MonitorSpec(30.38f, 6.85f, 9.13f, -1f, 0f, 0f, 4.59f, 2.80f, 25.36f, 7.28f, 5.62f),
        new MonitorSpec(18.57f, 24.59f, 9.13f, 0f, -1f, 0f, 4.59f, 2.80f, 18.14f, 19.57f, 5.62f),
        new MonitorSpec(30.38f, -5.52f, 9.13f, -1f, 0f, 0f, 4.59f, 2.80f, 25.36f, -5.09f, 5.62f),
        new MonitorSpec(9.42f, -18.55f, 9.13f, 0f, 1f, 0f, 4.59f, 2.80f, 9.85f, -13.53f, 5.62f),
        new MonitorSpec(-2.59f, -18.10f, 9.13f, 0f, 1f, 0f, 4.59f, 2.80f, -2.16f, -13.08f, 5.62f),
        new MonitorSpec(-21.44f, -18.10f, 9.13f, 0f, 1f, 0f, 4.59f, 2.80f, -21.01f, -13.08f, 5.62f),
        new MonitorSpec(-10.44f, 3.66f, 9.46f, 0f, 1f, 0f, 4.75f, 2.90f, -10.56f, 7.86f, 5.70f),
        new MonitorSpec(-3.04f, 3.56f, 9.46f, 0f, 1f, 0f, 4.75f, 2.90f, -2.85f, 7.82f, 5.70f),
        new MonitorSpec(3.43f, 3.56f, 9.46f, 0f, 1f, 0f, 4.75f, 2.90f, 3.67f, 7.86f, 5.70f)
    };

    public static GameObject BuildClassroom(Transform classroom, Material wood, Material metal, Material monitor,
        Material chair, Material column, Font screenFont, out StudentComputer[] students)
    {
        GameObject layout = new("Мебель кабинета");
        layout.transform.SetParent(classroom, false);
        var computers = new System.Collections.Generic.List<StudentComputer>();
        StudentComputer.ShuffleRoster();

        for (int i = 0; i < StudentMonitors.Length; i++)
        {
            MonitorSpec spec = StudentMonitors[i];
            Vector3 center = ToUnityPoint(spec.X, spec.Y, spec.Z);
            Vector3 normal = ToUnityDirection(spec.NX, spec.NY, spec.NZ).normalized;

            Transform station = new GameObject($"Место ученика {i + 1:00}").transform;
            station.SetParent(layout.transform, false);
            station.localPosition = center + normal * 0.006f;
            station.localRotation = Quaternion.LookRotation(-normal, Vector3.up);

            RectTransform screen = new GameObject("Рабочий экран", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            screen.SetParent(station, false);
            screen.sizeDelta = new Vector2(640, 340);
            screen.localPosition = Vector3.zero;
            screen.localRotation = Quaternion.identity;
            screen.localScale = new Vector3(spec.Width * ModelScale / 640f, spec.Height * ModelScale / 340f, 1f);
            screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            StudentComputer computer = station.gameObject.AddComponent<StudentComputer>();
            computer.Initialize(computers.Count + 1);
            computers.Add(computer);
            computer.Observe(new StudentScreenView(screen, screenFont, Vector2.zero, new Vector2(640, 340), false));

            Vector3 seat = ToUnityPoint(spec.SeatX, spec.SeatY, spec.SeatZ);
            computer.SeatPosition = layout.transform.TransformPoint(new Vector3(seat.x, seat.y - 0.49f, seat.z));
            if (computer.IsPresent)
            {
                Transform seatRoot = new GameObject($"Рабочее место ученика {i + 1:00}").transform;
                seatRoot.SetParent(layout.transform, false);
                seatRoot.localPosition = new Vector3(seat.x, seat.y - 0.49f, seat.z);
                seatRoot.localRotation = Quaternion.LookRotation(-normal, Vector3.up);
                StudentAvatar.Build(seatRoot, computer, 0f, 0f);
            }
        }

        students = computers.ToArray();
        return layout;
    }

    private static Vector3 ToUnityPoint(float x, float y, float z) =>
        ModelOrigin + ModelScale * new Vector3(-y, z, x);

    private static Vector3 ToUnityDirection(float x, float y, float z) =>
        new Vector3(-y, z, x);
}
