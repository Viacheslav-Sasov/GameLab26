using UnityEngine;

internal static class TeacherDeskRoom
{
    public static GameObject SpawnRearWorkstations(Transform classroom, Material wood, Material metal, Material monitorCase)
    {
        GameObject rows = new("Столы и компьютеры студентов");
        rows.transform.SetParent(classroom, false);
        Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        foreach (float x in new[] { -2.72f, 0f, 2.72f })
        foreach (float z in new[] { 2.15f, 4.45f, 6.35f })
        {
            Transform desk = new GameObject("Стол студента").transform;
            desk.SetParent(rows.transform, false);
            desk.localPosition = new Vector3(x, 0f, z);
            Box(desk, "Столешница", new(0f, 0.76f, 0f), new(1.32f, 0.09f, 0.71f), wood, cube);
            Box(desk, "Опора", new(-0.55f, 0.36f, 0f), new(0.075f, 0.72f, 0.53f), metal, cube);
            Box(desk, "Опора", new(0.55f, 0.36f, 0f), new(0.075f, 0.72f, 0.53f), metal, cube);
            Box(desk, "Монитор", new(0f, 1.1f, 0.08f), new(0.65f, 0.35f, 0.08f), monitorCase, cube);
            Box(desk, "Подставка", new(0f, 0.898f, 0.08f), new(0.082f, 0.2f, 0.1f), metal, cube);
        }
        return rows;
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

