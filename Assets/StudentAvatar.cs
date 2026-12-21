using System.Collections.Generic;
using UnityEngine;

internal sealed partial class StudentAvatar : MonoBehaviour
{
    private static readonly Color32[] Tops =
    {
        new(44, 87, 110, 255), new(143, 66, 78, 255), new(60, 68, 87, 255),
        new(103, 133, 129, 255), new(180, 118, 54, 255), new(103, 93, 150, 255),
        new(55, 103, 85, 255), new(188, 118, 102, 255), new(77, 95, 144, 255),
        new(67, 117, 129, 255), new(128, 65, 53, 255), new(161, 98, 120, 255), new(50, 59, 77, 255)
    };
    private static readonly Color32[] HairColors =
    {
        new(59, 41, 33, 255), new(105, 61, 43, 255), new(37, 32, 34, 255),
        new(157, 107, 62, 255), new(90, 65, 47, 255), new(192, 154, 98, 255)
    };
    private static readonly Color32[] SkinColors =
    {
        new(238, 187, 153, 255), new(252, 205, 176, 255), new(201, 143, 109, 255),
        new(228, 166, 130, 255), new(242, 195, 164, 255)
    };
    private static readonly Color Ink = new Color32(33, 34, 43, 255);
    private static readonly Color Cream = new Color32(241, 238, 226, 255);
    private static Material fabric;
    private static int activeModels;
    private readonly List<Mesh> ownedMeshes = new();
    private readonly StudentMesh shape = new();
    private StudentComputer computer;
    private Transform spine, head, eyes, brows, phone;
    private float phase, shoulderHeight, shoulderWidth, desktop, keyDepth, keyCenter;
    private Color skin, hair, shirt;
    private bool longHair, hoodie;

    public static void Build(Transform station, StudentComputer student, float x, float yaw)
    {
        var root = new GameObject("Студент · " + student.StudentName);
        root.transform.SetParent(station, false);
        root.transform.localPosition = new Vector3(x, 0, 0);
        root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var avatar = root.AddComponent<StudentAvatar>();
        avatar.computer = student;
        activeModels++;
        avatar.CreateBody();
        avatar.Animate(1f, 0);
    }

    private Transform Part(Transform parent, string label, Vector3 position)
    {
        var part = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        Mesh mesh = shape.Finish(label);
        ownedMeshes.Add(mesh);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = fabric;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return part.transform;
    }

    private void OnDestroy()
    {
        foreach (var mesh in ownedMeshes) Destroy(mesh);
        if (--activeModels == 0 && fabric) Destroy(fabric);
    }

    private void CreateBody()
    {
        if (!fabric) fabric = new Material(Resources.Load<Shader>("StudentFabric")) { name = "Студенты" };
        int id = computer.Number;
        phase = id * 1.73f;
        longHair = computer.UsesLongHair;
        hoodie = id % 3 != 0;
        shirt = Tops[id - 1];
        skin = SkinColors[(id * 3) % SkinColors.Length];
        hair = HairColors[(id - 1) % HairColors.Length];
        shoulderHeight = (longHair ? .435f : .469f) + .015f * Mathf.Sin(phase);
        shoulderWidth = (longHair ? .171f : .199f) + .009f * Mathf.Cos(phase);
        Vector3 screen = transform.InverseTransformPoint(computer.transform.position);
        desktop = screen.y - .385f;
        keyDepth = screen.z - .23f;
        keyCenter = screen.x;
        CreateLegs();
        CreateTorso();
        CreateHead(id);
        left = CreateArm(-1);
        right = CreateArm(1);
        shape.Box(Ink, Vector3.zero, new(.077f, .011f, .152f));
        shape.Box(new Color32(72, 131, 167, 255), new(0, .006f, 0), new(.069f, .002f, .139f));
        shape.Box(Cream, new(0, .008f, .03f), new(.053f, .001f, .013f));
        phone = Part(transform, "Телефон", PhoneHome);
        phone.gameObject.SetActive(false);
    }

    private void CreateLegs()
    {
        Color denim = Color.Lerp(Ink, new Color32(72, 98, 126, 255), .35f + .3f * Mathf.Sin(phase));
        shape.Oval(denim, new(0, .487f, .018f), new(.172f, .098f, .135f));
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .107f;
            float foot = .39f + side * .043f * Mathf.Sin(phase);
            shape.Oval(denim, new(x, .492f, .191f), new(.081f, .087f, .244f), 0, 3);
            shape.Bar(denim, new(x, .467f, .369f), new(x, .1f, foot), .061f);
            shape.Oval(denim, new(x, .434f, .37f), new(.07f, .088f, .073f));
            shape.Oval(Cream, new(x, -.068f, foot + .052f), new(.067f, .024f, .142f));
            shape.Oval(Ink, new(x, -.033f, foot + .052f), new(.065f, .052f, .138f));
            shape.Bar(Cream, new(x, .008f, foot), new(x, .107f, foot), .048f);
            for (int i = 0; i < 3; i++)
                shape.Bar(Cream, new(x - .03f, .021f, foot + .05f + i * .017f),
                    new(x + .03f, .021f, foot + .05f + i * .017f), .004f);
        }
        Part(transform, "Джинсы и кеды", Vector3.zero);
    }

    private void CreateTorso()
    {
        float h = shoulderHeight;
        float w = shoulderWidth;
        Color seam = shirt * .73f;
        shape.Loft(shirt, (-.036f, .152f, .111f, 0), (.04f, .168f, .122f, 0),
            (.14f, w * .83f, .112f, 0), (.31f, w, .127f, .009f),
            (h - .033f, w + .018f, .108f, 0), (h + .017f, w, .085f, 0), (h + .058f, .077f, .068f, .006f));
        shape.Loft(seam, (-.038f, .151f, .113f, 0), (-.003f, .164f, .12f, 0));
        shape.Bar(skin * .94f, new(0, h, .01f), new(0, h + .14f, .03f), .054f);
        shape.Oval(seam, new(0, h + .047f, 0), new(.097f, .026f, .085f));
        if (hoodie)
        {
            shape.Oval(seam, new(0, h - .021f, -.084f), new(.158f, .119f, .079f));
            shape.Oval(shirt, new(0, h + .023f, -.073f), new(.163f, .094f, .088f));
            for (int side = -1; side <= 1; side += 2)
            {
                shape.Oval(shirt, new(side * .084f, h + .043f, -.006f), new(.054f, .055f, .095f), side * 20);
                Vector3 end = new(side * .041f, h - .12f + side * .012f, .139f);
                shape.Bar(Cream, new(side * .068f, h + .034f, .077f), end, .003f);
                shape.Bar(Ink, end, end + Vector3.down * .015f, .004f);
            }
        }
        else
        {
            shape.Oval(Cream, new(0, h + .05f, .015f), new(.078f, .025f, .077f));
            shape.Bar(seam, new(0, 0, .12f), new(0, h - .08f, .137f), .005f);
            shape.Box(Cream, new(.092f, h - .096f, .12f), new(.055f, .019f, .009f));
        }
        spine = Part(transform, hoodie ? "Худи" : "Свитшот", new(0, .492f, .026f));
    }

    private void CreateHead(int id)
    {
        // Narrow chin, cheekbones, temples and crown relative to the neck pivot.
        shape.Loft(skin, (-.009f, .032f, .037f, .047f), (.018f, .063f, .068f, .025f),
            (.073f, .085f, .093f, .008f), (.121f, .087f, .099f, .002f),
            (.167f, .084f, .094f, 0), (.205f, .067f, .077f, 0), (.23f, .025f, .033f, 0));
        shape.Oval(skin * .95f, new(0, .078f, .099f), new(.013f, .024f, .015f), 0, -17);
        Color lip = Color.Lerp(skin, new Color32(127, 53, 48, 255), .72f);
        shape.Oval(lip, new(0, .042f, .096f), new(.022f, .003f, .004f));
        for (int s = -1; s <= 1; s += 2)
        {
            shape.Oval(skin, new(s * .085f, .086f, -.004f), new(.016f, .029f, .017f));
            shape.Oval(skin * .78f, new(s * .096f, .087f, 0), new(.006f, .016f, .009f));
            if (id % 4 == 1)
            {
                for (int j = 0; j < 12; j++)
                {
                    Vector3 Frame(float a) => new(s * .036f + .031f * Mathf.Cos(a), .101f + .022f * Mathf.Sin(a), .108f);
                    shape.Bar(Ink, Frame(j * Mathf.PI / 6), Frame((j + 1) * Mathf.PI / 6), .0025f);
                }
                shape.Bar(Ink, new(s * .066f, .108f, .108f), new(s * .092f, .105f, 0), .0025f);
            }
        }
        if (id % 4 == 1) shape.Bar(Ink, new(-.008f, .104f, .108f), new(.008f, .104f, .108f), .0025f);
        Hairstyle(id);
        head = Part(spine, "Голова", new(0, shoulderHeight + .094f, .034f));
        for (int s = -1; s <= 1; s += 2)
        {
            shape.Oval(Cream, new(s * .033f, 0, .091f), new(.017f, .008f, .007f));
            shape.Oval(Ink, new(s * .032f, 0, .096f), new(.007f, .007f, .004f));
            shape.Oval(Color.white, new(s * .032f - .002f, .003f, .1f), new(.002f, .002f, .001f));
            shape.Bar(hair, new(s * .017f, .005f, .098f), new(s * .049f, .006f, .088f), .0018f);
        }
        eyes = Part(head, "Глаза", new(0, .101f, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 arch = new(s * .041f, .004f, .089f);
            shape.Bar(hair, new(s * .014f, 0, .1f), arch, .004f);
            shape.Bar(hair, arch, new(s * .059f, -.003f, .073f), .003f);
        }
        brows = Part(head, "Брови", new(0, .124f, 0));
    }

    private void Hairstyle(int id)
    {
        shape.Oval(hair, new(0, .154f, -.027f), new(.098f, .098f, .104f));
        shape.Oval(hair, new(0, .107f, -.059f), new(.083f, .083f, .064f));
        float sweep = id % 3 == 0 ? -1 : 1;
        for (int i = -3; i <= 3; i++)
        {
            float x = i * .021f;
            float lift = .007f * Mathf.Sin(i * 2 + phase) + (id % 3 == 1 ? i * .006f : 0);
            float length = longHair ? .047f : id % 3 == 0 ? .032f : .054f;
            shape.Oval(hair * (.93f + .03f * i), new(x, .193f + lift, .054f - Mathf.Abs(x) * .33f),
                new(.034f, length, .052f), sweep * (22 + 4 * i), -18);
        }
        for (int s = -1; s <= 1; s += 2)
            shape.Oval(hair, new(s * .079f, .151f, .019f), new(.016f, .055f, .045f), s * 10);
        if (id == 3 || id == 10 || id == 13)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                shape.Oval(Ink, new(s * .105f, .09f, -.006f), new(.023f, .05f, .046f));
                shape.Oval(shirt, new(s * .123f, .09f, -.006f), new(.008f, .033f, .031f));
                shape.Bar(Ink, new(s * .105f, .09f, -.006f), new(s * .106f, .18f, -.02f), .011f);
            }
            for (int j = 0; j < 12; j++)
            {
                Vector3 Band(float a) => new(.106f * Mathf.Cos(a), .18f + .086f * Mathf.Sin(a), -.02f);
                shape.Bar(Ink, Band(j * Mathf.PI / 12), Band((j + 1) * Mathf.PI / 12), .012f);
            }
        }
        if (longHair)
        {
            if (id % 3 == 0)
            {
                shape.Oval(hair, new(0, .214f, -.11f), new(.068f, .066f, .069f));
                shape.Oval(shirt, new(0, .199f, -.094f), new(.071f, .021f, .06f), 0, 35);
            }
            else if (id % 3 == 1)
            {
                shape.Oval(hair, new(0, .025f, -.1f), new(.11f, .175f, .059f), 0, 11);
                for (int s = -1; s <= 1; s += 2)
                    shape.Oval(hair, new(s * .088f, .022f, .005f), new(.025f, .147f, .069f), s * 4);
            }
            else
            {
                shape.Oval(shirt, new(0, .149f, -.125f), new(.044f, .042f, .029f));
                shape.Oval(hair, new(0, .046f, -.16f), new(.052f, .135f, .048f), -7, 12);
            }
        }
        else if (id % 3 == 2)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                shape.Oval(hair * (.9f + .12f * Mathf.Cos(i)), new(.071f * Mathf.Sin(a), .204f, .078f * Mathf.Cos(a)),
                    new(.04f, .047f, .038f));
            }
        }
    }
}
