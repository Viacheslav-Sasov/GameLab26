using UnityEngine;

internal static class TeacherDeskRoom
{
    private const float DeskHeight = 0.76f;

    public static GameObject BuildClassroom(Transform classroom, Material wood, Material metal, Material monitor,
        Material chair, Material column, Font screenFont, out StudentComputer[] students)
    {
        GameObject layout = new("Мебель кабинета");
        layout.transform.SetParent(classroom, false);
        Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        // Колонна у стены с окнами, между вторым и третьим окном.
        Box(layout.transform, "Колонна", new Vector3(-4.42f, 1.6f, 0.5f), new Vector3(0.26f, 3.2f, 0.4f), column, cube);

        // Четыре места вдоль стены с окнами — ученики сидят лицом к окнам.
        foreach (float z in new[] { 6f, 3.6f, 1.5f, -1.9f })
            StudentPlace(layout.transform, "Место ученика у окна", new Vector3(-3.2f, 0f, z), -90f, wood, metal, monitor, chair, cube);

        // Два места вдоль задней стены.
        foreach (float x in new[] { -1.2f, 1.7f })
            StudentPlace(layout.transform, "Место ученика у задней стены", new Vector3(x, 0f, 6.6f), 0f, wood, metal, monitor, chair, cube);

        // Четыре места вдоль правой стены, рядом с дверью.
        foreach (float z in new[] { 6f, 3.6f, 1.5f, -0.6f })
            StudentPlace(layout.transform, "Место ученика у правой стены", new Vector3(3.2f, 0f, z), 90f, wood, metal, monitor, chair, cube);

        CentralIsland(layout.transform, wood, metal, monitor, chair, cube);
        var computers = new System.Collections.Generic.List<StudentComputer>();
        // Only student stations join Veyon; the extra teacher station is excluded.
        foreach (Transform station in layout.GetComponentsInChildren<Transform>())
        {
            if (!station.name.StartsWith("Место ученика")) continue;
            StudentComputer computer = station.gameObject.AddComponent<StudentComputer>();
            computer.Initialize(computers.Count + 1);
            computers.Add(computer);
            bool island = station.parent.name == "Центральный стол";
            RectTransform screen = new GameObject("Рабочий экран", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            screen.SetParent(station, false);
            screen.sizeDelta = new Vector2(640, 340);
            screen.localScale = Vector3.one * 0.00094f;
            screen.localPosition = island ? new Vector3(-0.545f, 1.1f, 0) : new Vector3(0, 1.1f, 1.035f);
            screen.localRotation = island ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            computer.Observe(new StudentScreenView(screen, screenFont, Vector2.zero, new Vector2(640, 340), false));
            if (computer.IsPresent)
                StudentAvatar.Build(station, computer, island ? -1.35f : 0f, island ? 90f : 0f);
        }
        students = computers.ToArray();
        return layout;
    }

    private static void StudentPlace(Transform parent, string name, Vector3 seat, float yaw,
        Material wood, Material metal, Material monitor, Material chair, Mesh cube)
    {
        Transform place = new GameObject(name).transform;
        place.SetParent(parent, false);
        place.localPosition = seat;
        place.localRotation = Quaternion.Euler(0f, yaw, 0f);

        Box(place, "Столешница", new Vector3(0f, DeskHeight, 0.8f), new Vector3(1.32f, 0.09f, 0.71f), wood, cube);
        Box(place, "Опора", new Vector3(-0.55f, 0.36f, 0.8f), new Vector3(0.075f, 0.72f, 0.53f), metal, cube);
        Box(place, "Опора", new Vector3(0.55f, 0.36f, 0.8f), new Vector3(0.075f, 0.72f, 0.53f), metal, cube);
        Box(place, "Монитор", new Vector3(0f, 1.1f, 1.08f), new Vector3(0.65f, 0.35f, 0.08f), monitor, cube);
        Box(place, "Подставка", new Vector3(0f, 0.898f, 1.08f), new Vector3(0.082f, 0.2f, 0.1f), metal, cube);
        Box(place, "Сиденье", new Vector3(0f, 0.45f, 0f), new Vector3(0.48f, 0.07f, 0.43f), chair, cube);
        Box(place, "Спинка", new Vector3(0f, 0.69f, -0.25f), new Vector3(0.48f, 0.38f, 0.07f), chair, cube);
    }

    private static void CentralIsland(Transform parent, Material wood, Material metal, Material monitor, Material chair, Mesh cube)
    {
        Transform island = new GameObject("Центральный стол").transform;
        island.SetParent(parent, false);
        island.localPosition = new Vector3(-0.35f, 0f, 3.25f);

        Box(island, "Столешница", new Vector3(0f, DeskHeight, 0f), new Vector3(1.8f, 0.09f, 5.1f), wood, cube);
        Box(island, "Опора", new Vector3(-0.8f, 0.36f, 0f), new Vector3(0.07f, 0.72f, 4.9f), metal, cube);
        Box(island, "Опора", new Vector3(0.8f, 0.36f, 0f), new Vector3(0.07f, 0.72f, 4.9f), metal, cube);

        foreach (float z in new[] { 5.2f, 3.25f, 1.3f })
            IslandStation(island, "Место ученика за центральным столом", z, -1f, metal, monitor, chair, cube);

        IslandStation(island, "Место учителя за центральным столом", 3.25f, 1f, metal, monitor, chair, cube);
    }

    private static void IslandStation(Transform island, string name, float z, float side, Material metal, Material monitor,
        Material chair, Mesh cube)
    {
        Transform station = new GameObject(name).transform;
        station.SetParent(island, false);
        station.localPosition = new Vector3(0f, 0f, z - island.localPosition.z);

        float chairX = 1.35f * side;
        float monitorX = 0.5f * side;

        Box(station, "Сиденье", new Vector3(chairX, 0.45f, 0f), new Vector3(0.43f, 0.07f, 0.48f), chair, cube);
        Box(station, "Спинка", new Vector3(chairX + 0.25f * side, 0.69f, 0f), new Vector3(0.07f, 0.38f, 0.48f), chair, cube);
        Box(station, "Монитор", new Vector3(monitorX, 1.1f, 0f), new Vector3(0.08f, 0.35f, 0.65f), monitor, cube);
        Box(station, "Подставка", new Vector3(monitorX, 0.898f, 0f), new Vector3(0.1f, 0.2f, 0.08f), metal, cube);
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, Mesh cube)
    {
        GameObject part = new(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<MeshFilter>().sharedMesh = cube;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
    }
}
