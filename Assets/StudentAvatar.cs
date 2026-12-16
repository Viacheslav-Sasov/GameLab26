using System.Collections.Generic;
using UnityEngine;

// Primitive stand-in for a student; the pose follows the same activity state as the screen.
internal sealed class StudentAvatar : MonoBehaviour
{
    private static readonly Color32[] Shirts =
    {
        new Color32(52, 96, 128, 255), new Color32(142, 72, 78, 255), new Color32(180, 142, 66, 255),
        new Color32(78, 104, 78, 255), new Color32(104, 86, 132, 255), new Color32(64, 122, 112, 255)
    };
    private static readonly Color32[] Skins =
    {
        new Color32(242, 208, 178, 255), new Color32(224, 180, 146, 255), new Color32(196, 148, 112, 255)
    };
    private static readonly Color32[] Hairs =
    {
        new Color32(58, 42, 36, 255), new Color32(32, 30, 32, 255), new Color32(124, 94, 62, 255), new Color32(186, 156, 96, 255)
    };
    private static readonly Color32[] Pants =
    {
        new Color32(52, 58, 70, 255), new Color32(64, 66, 72, 255), new Color32(46, 52, 60, 255)
    };
    private static readonly Dictionary<Color, Material> paints = new();
    private static Mesh cube, sphere, capsule;
    private static readonly Vector3 TorsoHome = new(0f, 0.5f, 0.02f);

    private StudentComputer computer;
    private Transform torso;
    private Transform head;
    private Transform leftArm;
    private Transform rightArm;
    private float phase;

    public static void Build(Transform station, StudentComputer student, float x, float yaw)
    {
        GameObject root = new("Ученик");
        root.transform.SetParent(station, false);
        root.transform.localPosition = new Vector3(x, 0f, 0f);
        root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        StudentAvatar avatar = root.AddComponent<StudentAvatar>();
        avatar.computer = student;
        avatar.phase = student.Number * 0.73f;
        avatar.CreateBody();
    }

    private void CreateBody()
    {
        int seed = computer.Number - 1;
        Color shirt = Shirts[seed % Shirts.Length];
        Color skin = Skins[seed % Skins.Length];
        Color hair = Hairs[seed % Hairs.Length];
        Color pants = Pants[seed % Pants.Length];
        Color shoes = new Color32(32, 34, 38, 255);

        Mesh box = GetMesh(ref cube, "Cube.fbx");
        Mesh ball = GetMesh(ref sphere, "Sphere.fbx");
        Mesh pill = GetMesh(ref capsule, "Capsule.fbx");

        // Ноги под столом.
        for (int side = -1; side <= 1; side += 2)
        {
            Part(transform, "Бедро", pill, new Vector3(side * 0.1f, 0.46f, 0.18f), new Vector3(0.14f, 0.19f, 0.14f), pants, Quaternion.Euler(90f, 0f, 0f));
            Part(transform, "Голень", pill, new Vector3(side * 0.1f, 0.23f, 0.4f), new Vector3(0.12f, 0.19f, 0.12f), pants);
            Part(transform, "Обувь", box, new Vector3(side * 0.1f, 0.04f, 0.5f), new Vector3(0.13f, 0.08f, 0.24f), shoes);
        }

        torso = new GameObject("Туловище").transform;
        torso.SetParent(transform, false);
        torso.localPosition = TorsoHome;
        Part(torso, "Корпус", box, new Vector3(0f, 0.2f, 0f), new Vector3(0.4f, 0.42f, 0.26f), shirt);
        Part(torso, "Шея", pill, new Vector3(0f, 0.42f, 0.01f), new Vector3(0.08f, 0.04f, 0.08f), skin);

        head = new GameObject("Голова").transform;
        head.SetParent(torso, false);
        head.localPosition = new Vector3(0f, 0.42f, 0.01f);
        Part(head, "Лицо", ball, new Vector3(0f, 0.09f, 0f), new Vector3(0.2f, 0.22f, 0.2f), skin);
        Part(head, "Волосы", ball, new Vector3(0f, 0.15f, -0.015f), new Vector3(0.21f, 0.13f, 0.21f), hair);

        leftArm = Arm("Левая рука", -1f, pill, ball, shirt, skin);
        rightArm = Arm("Правая рука", 1f, pill, ball, shirt, skin);
    }

    private Transform Arm(string name, float side, Mesh pill, Mesh ball, Color sleeve, Color skin)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(torso, false);
        pivot.localPosition = new Vector3(side * 0.22f, 0.34f, 0.02f);
        Part(pivot, "Плечо", pill, new Vector3(0f, -0.17f, 0f), new Vector3(0.1f, 0.18f, 0.1f), sleeve);
        Part(pivot, "Кисть", ball, new Vector3(0f, -0.35f, 0f), new Vector3(0.09f, 0.09f, 0.09f), skin);
        return pivot;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || computer == null) return;
        float t = Time.time + phase;
        float blend = 1f - Mathf.Exp(-7f * dt);
        int activity = computer.Activity;

        bool typing = activity == 0 || activity == 2 || activity == 5 || activity == 6 || activity == 8 || activity == 9;
        bool reading = activity == 1;
        bool submitting = activity == 3;
        bool table = activity == 4;
        bool resting = activity == 7 || activity == 10;

        float lean = resting ? -5f : reading ? 9f : typing ? 4f : 2f;
        torso.localPosition = TorsoHome + new Vector3(0f, Mathf.Sin(t * 1.6f) * 0.004f, 0f);
        torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(lean, 0f, 0f), blend);

        float look = resting ? Mathf.Sin(t * 0.6f) * 16f : table ? -8f : 0f;
        float tilt = reading ? 16f : typing ? 7f : resting ? -3f : 0f;
        head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(tilt, look, 0f), blend);

        float arm = submitting ? -70f : resting ? -12f : reading ? -62f : typing ? -78f : -55f;
        float swing = typing ? Mathf.Sin(t * (activity == 8 ? 14f : 9f)) * (activity == 8 ? 12f : 5f) : 0f;
        float wave = submitting ? Mathf.Sin(t * 5f) * 8f : 0f;
        leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(arm + swing * 0.4f, 0f, 5f), blend);
        rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation,
            Quaternion.Euler((submitting ? -160f : arm) - swing, 0f, -5f + wave), blend);
    }

    private static Transform Part(Transform parent, string name, Mesh mesh, Vector3 position, Vector3 scale,
        Color color, Quaternion? rotation = null)
    {
        GameObject part = new(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        if (rotation.HasValue) part.transform.localRotation = rotation.Value;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
        return part.transform;
    }

    private static Material Paint(Color color)
    {
        if (paints.TryGetValue(color, out Material cached)) return cached;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
        Material material = new(shader) { name = "Ученик" };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.color = color;
        paints[color] = material;
        return material;
    }

    private static Mesh GetMesh(ref Mesh cache, string name)
    {
        if (cache == null) cache = Resources.GetBuiltinResource<Mesh>(name);
        return cache;
    }
}
