using System;
using System.Collections.Generic;
using UnityEngine;

// The same camera is used for the seated view and this short, non-interactive flyover.
// All physical phones are authored in SampleScene; only their occupancy changes per lesson.
internal sealed class PhoneCountSequence
{
    private const float Approach = .85f, Step = .3f, Result = 2.5f, Return = .85f;
    private readonly Camera camera;
    private readonly Transform tray;
    private readonly ClassroomSession session;
    private readonly Font font;
    private readonly Action refreshJournal;
    private readonly List<Transform> phones = new();
    private readonly List<PhoneAppearance> appearances = new();
    private Transform teacherSlot;
    private Transform teacherPhoneModel;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly Color32[] CaseColors =
    {
        new(42,46,53,255), new(35,65,110,255), new(122,43,55,255),
        new(75,108,90,255), new(125,111,161,255), new(141,119,87,255),
        new(50,61,77,255), new(36,105,121,255), new(135,143,151,255),
        new(102,54,86,255), new(30,32,36,255), new(152,91,62,255),
        new(98,114,130,255)
    };

    private sealed class PhoneAppearance
    {
        public Mesh Mesh;
        public Material[] Materials;
        public Quaternion Rotation;
        public Vector3 Scale;
        public float Fit;
    }
    private int lesson;
    private bool asked;
    private int[] missing = Array.Empty<int>();
    private float answerUntil;
    private bool completed, reported;
    private float offeredAt, startedAt;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float startFov;
    private GUIStyle small, heading, number, marker;

    internal bool Active { get; private set; }
    private bool Offered => tray != null && !completed && !Active;
    private float Sweep => phones.Count * Step;
    private float Elapsed => Time.unscaledTime - startedAt;
    private float Scale => Mathf.Clamp(Screen.height / 720f, .65f, 1.7f);

    internal PhoneCountSequence(Camera camera, Transform tray, ClassroomSession session, Font font, Action refreshJournal)
    {
        this.camera = camera;
        this.tray = tray;
        this.session = session;
        this.font = font;
        this.refreshJournal = refreshJournal;
        PreparePhoneModels();
        SyncLesson();
    }

    internal void SyncLesson()
    {
        if (Active || session == null || lesson == session.Lab) return;
        lesson = session.Lab;
        completed = false;
        offeredAt = Time.unscaledTime;
        asked = false;
        missing = Array.Empty<int>();
        answerUntil = 0;
        ArrangePhones();
    }

    private void PreparePhoneModels()
    {
        if (tray == null || tray.parent == null) return;
        // The white, three-camera teacher phone is the distinct original model.
        // It remains a separate prop rather than becoming a student phone slot.
        string[] studentModels = { "Куб.029", "Куб.030", "Куб.038", "Куб.041", "Куб.049", "Куб.056" };
        var originals = new Dictionary<string, Transform>();
        Transform teacherPhone = null;
        foreach (Transform t in tray.parent.GetComponentsInChildren<Transform>(true))
        {
            if (!t.TryGetComponent<MeshFilter>(out var mesh) || mesh.sharedMesh == null ||
                !t.TryGetComponent<MeshRenderer>(out _)) continue;
            if (t.name == "Куб.028") teacherPhone = t;
            else if (Array.IndexOf(studentModels, t.name) >= 0) originals[t.name] = t;
        }
        if (teacherPhone != null) PlaceTeacherPhone(teacherPhone);
        if (originals.Count != studentModels.Length) return;
        foreach (string name in studentModels)
        {
            Transform source = originals[name];
            MeshRenderer renderer = source.GetComponent<MeshRenderer>();
            Vector3 size = renderer.bounds.size;
            if (size.x <= 0 || size.y <= 0 || size.z <= 0) { appearances.Clear(); return; }
            appearances.Add(new PhoneAppearance
            {
                Mesh = source.GetComponent<MeshFilter>().sharedMesh,
                Materials = renderer.sharedMaterials,
                Rotation = source.rotation,
                Scale = source.lossyScale,
                Fit = Mathf.Min(.045f / size.x, .124f / size.y, .089f / size.z)
            });
        }
        foreach (Transform original in originals.Values) original.gameObject.SetActive(false);
    }

    private void PlaceTeacherPhone(Transform phone)
    {
        // Reserve one authored compartment for the teacher. The white original
        // remains separate from the student's roster and never gets a student number.
        teacherSlot = tray.Find("Phone 13");
        if (teacherSlot == null) return;
        teacherPhoneModel = phone;
        phone.gameObject.SetActive(true);
        Bounds bounds = phone.GetComponent<MeshRenderer>().bounds;
        Vector3 size = bounds.size;
        if (size.x > 0f && size.y > 0f && size.z > 0f)
        {
            float fit = Mathf.Min(1f, .048f / size.x, .135f / size.y, .096f / size.z);
            phone.localScale *= fit;
        }
        bounds = phone.GetComponent<MeshRenderer>().bounds;
        phone.position += teacherSlot.position - bounds.center;
        teacherSlot.gameObject.SetActive(false);
    }

    private void ApplyAppearance(Transform slot, int index)
    {
        Transform body = slot.Find("Body"), display = slot.Find("Display");
        if (body == null || display == null) return;
        MeshRenderer renderer = body.GetComponent<MeshRenderer>();
        Color32 tint = CaseColors[index % CaseColors.Length];
        if (appearances.Count > 0)
        {
            // Each original gets used before repeating; repeated variants have different
            // proportions and case finishes. Keep the original screen and cameras.
            PhoneAppearance style = appearances[index % appearances.Count];
            MeshFilter mesh = body.GetComponent<MeshFilter>();
            mesh.sharedMesh = style.Mesh;
            renderer.sharedMaterials = style.Materials;
            body.rotation = style.Rotation;
            float width = .88f + (index % 4) * .055f;
            float length = .86f + ((index * 3) % 5) * .055f;
            float thickness = .88f + (index % 3) * .09f;
            body.localScale = Vector3.Scale(style.Scale, new Vector3(width, thickness, length)) * style.Fit;
            body.localPosition = Vector3.zero;
            body.position += slot.position - body.TransformPoint(mesh.sharedMesh.bounds.center);
            display.gameObject.SetActive(false);
        }
        else
        {
            // If a different classroom model is installed, keep the existing slot geometry.
            body.localScale = new Vector3(.039f + (index % 4)*.002f, .119f + (index % 3)*.009f, .011f + (index % 3)*.001f);
        }

        Material[] materials = renderer.sharedMaterials;
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < materials.Length; i++)
        {
            renderer.SetPropertyBlock(null, i);
            if (materials[i] == null || !materials[i].HasProperty(BaseColor)) continue;
            string name = materials[i].name;
            bool caseMaterial = appearances.Count == 0 || name.Contains("Classroom_C_032") || name.Contains("Classroom_C_033");
            if (!caseMaterial) continue;
            // Alternate the frame shade without tinting camera lenses and the display.
            block.Clear();
            Color color = name.Contains("Classroom_C_033") ? Color.Lerp(tint, Color.black, .17f) : (Color)tint;
            block.SetColor(BaseColor, color);
            renderer.SetPropertyBlock(block, i);
        }
    }

    private void ArrangePhones()
    {
        phones.Clear();
        if (tray == null) return;
        var front = new List<Transform>();
        var back = new List<Transform>();
        foreach (Transform phone in tray)
        {
            // Ignore any future decorative tray children.
            if (!phone.name.StartsWith("Phone ", StringComparison.Ordinal) || phone.Find("Body") == null) continue;
            phone.gameObject.SetActive(false);
            if (phone == teacherSlot) continue;
            (phone.localPosition.z < .058f ? front : back).Add(phone);
        }
        front.Sort((a, b) => a.localPosition.x.CompareTo(b.localPosition.x));
        back.Sort((a, b) => b.localPosition.x.CompareTo(a.localPosition.x));
        int count = Mathf.Min(session.TrayPhoneCount, front.Count + back.Count);
        int frontCount = Mathf.Clamp((count + 1) / 2, Mathf.Max(0, count-back.Count), front.Count);
        ChooseRow(front, frontCount);
        ChooseRow(back, count-frontCount);
    }

    private void ChooseRow(List<Transform> row, int count)
    {
        for (int i = 0; i < count; i++)
        {
            int index = count == 1 ? row.Count / 2 : Mathf.RoundToInt(i * (row.Count - 1f) / (count - 1f));
            Transform phone = row[index];
            phone.gameObject.SetActive(true);
            ApplyAppearance(phone, phones.Count);
            phones.Add(phone);
        }
    }

    private bool CanAsk => completed && session.MissingPhoneCount > 0;
    private Rect AskRect()
    {
        float w = Mathf.Min(370f * Scale, Screen.width - 24f);
        return new Rect((Screen.width-w)*.5f, 14f*Scale, w, 46f*Scale);
    }

    private Rect OfferRect()
    {
        float s = Scale;
        float width = Mathf.Min(360f * s, Screen.width - 24f);
        float t = Smooth((Time.unscaledTime - offeredAt) / .38f);
        return new Rect((Screen.width - width) * .5f, Mathf.Lerp(-65f * s, 14f * s, t), width, 58f * s);
    }

    // Screen-space input is consumed here before a click can reach the computer or power switch.
    internal bool HandlePointer(Vector2 pointer, bool pressed, bool canStart)
    {
        Vector2 p = new(pointer.x, Screen.height - pointer.y);
        if (CanAsk && AskRect().Contains(p))
        {
            if (pressed && canStart)
            {
                if (!asked)
                {
                    missing = session.AskMissingPhones();
                    asked = true;
                    answerUntil = Time.unscaledTime + 5f;
                    foreach (int index in missing) session.Students[index].RollCallUntil = Time.time + 4f;
                }
                else
                {
                    session.SubmitMissingPhones();
                    foreach (int index in missing) session.Students[index].RollCallUntil = 0;
                    asked = false; missing = Array.Empty<int>(); answerUntil = 0;
                    ArrangePhones(); completed = false; offeredAt = Time.unscaledTime;
                }
                refreshJournal?.Invoke();
            }
            return true;
        }
        if (!Offered || !OfferRect().Contains(p)) return false;
        if (pressed && canStart)
        {
            Active = true;
            reported = false;
            startedAt = Time.unscaledTime;
            startPosition = camera.transform.position;
            startRotation = camera.transform.rotation;
            startFov = camera.fieldOfView;
        }
        return true;
    }

    internal void Tick()
    {
        if (!Active) return;
        float time = Elapsed;
        Pose first = phones.Count == 0 ? WidePose() : PhonePose(0);
        Pose last = phones.Count == 0 ? first : PhonePose(phones.Count - 1);
        Pose wide = WidePose();
        Pose pose;
        float fov;
        if (time < Approach)
        {
            float t = Smooth(time / Approach);
            pose = new Pose(Arc(startPosition, first.position, t, .65f), Quaternion.Slerp(startRotation, first.rotation, t));
            fov = Mathf.Lerp(startFov, 50f, t);
        }
        else if (time < Approach + Sweep)
        {
            float step = (time - Approach) / Step;
            int current = Mathf.Min(Mathf.FloorToInt(step), phones.Count - 1);
            Pose a = PhonePose(current), b = PhonePose(Mathf.Min(current + 1, phones.Count - 1));
            pose = Lerp(a, b, Smooth((step - current - .6f) / .4f));
            fov = 50f;
        }
        else if (time < Approach + Sweep + Result)
        {
            if (!reported)
            {
                reported = true;
                session.RecordTrayCheck();
                refreshJournal?.Invoke();
            }
            float t = Smooth((time - Approach - Sweep) / .45f);
            pose = Lerp(last, wide, t);
            fov = Mathf.Lerp(50f, 54f, t);
        }
        else
        {
            float t = Smooth((time - Approach - Sweep - Result) / Return);
            pose = new Pose(Arc(wide.position, startPosition, t, .65f), Quaternion.Slerp(wide.rotation, startRotation, t));
            fov = Mathf.Lerp(54f, startFov, t);
            if (t >= 1f)
            {
                Active = false;
                completed = true;
            }
        }
        camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
        camera.fieldOfView = fov;
    }

    private Pose PhonePose(int index)
    {
        Vector3 target = PhoneBounds(phones[index]).center;
        // Offset the view to the aisle side and above the open compartments.
        Vector3 eye = target + tray.up * .39f - tray.forward * .16f;
        return new Pose(eye, Quaternion.LookRotation(target - eye, tray.forward));
    }

    private static Bounds PhoneBounds(Transform phone)
    {
        var body = phone.Find("Body");
        return body != null && body.TryGetComponent<Renderer>(out var renderer) ? renderer.bounds : new Bounds(phone.position, Vector3.one * .05f);
    }

    private Pose WidePose()
    {
        Vector3 target = tray.TransformPoint(new Vector3(0f, .06f, .058f));
        Vector3 eye = target + tray.up * .78f - tray.forward * .26f;
        return new Pose(eye, Quaternion.LookRotation(target - eye, tray.forward));
    }

    private static Pose Lerp(Pose a, Pose b, float t) => new(Vector3.Lerp(a.position, b.position, t), Quaternion.Slerp(a.rotation, b.rotation, t));
    private static Vector3 Arc(Vector3 a, Vector3 b, float t, float height) => Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * height);
    private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

    internal void Draw(Vector2 pointer)
    {
        if (!Offered && !Active && !CanAsk) return;
        EnsureStyles();
        float s = Scale;
        if (CanAsk && !Active)
        {
            Rect r = AskRect();
            Vector2 p = new(pointer.x, Screen.height - pointer.y);
            Panel(r, r.Contains(p) ? new Color32(39,78,88,250) : new Color32(23,42,52,246));
            Label(r, asked ? "Попросить сдать телефоны" : $"Кто не сдал телефон?  ·  {session.MissingPhoneCount}", heading, 17, 1f);
            if (asked && Time.unscaledTime < answerUntil)
            {
                float w = Mathf.Min(380f*s, Screen.width-24f);
                Rect box = new((Screen.width-w)*.5f, 128f*s, w, (42+missing.Length*24)*s);
                Panel(box, new Color32(23,42,52,238));
                Label(new Rect(box.x,box.y+3*s,w,30*s), "Признались, что не сдали:", heading,16,1f);
                for (int i=0;i<missing.Length;i++)
                    Label(new Rect(box.x,box.y+(34+24*i)*s,w,24*s), session.Students[missing[i]].Name,small,15,1f);
            }
            return;
        }
        if (Offered)
        {
            Rect r = OfferRect();
            bool over = r.Contains(new Vector2(pointer.x, Screen.height - pointer.y));
            Panel(new Rect(r.x, r.y + 3f * s, r.width, r.height), new Color32(0, 0, 0, 90));
            Panel(r, over ? new Color32(39, 78, 88, 250) : new Color32(23, 42, 52, 246));
            Panel(new Rect(r.x, r.y, 4f * s, r.height), new Color32(103, 220, 193, 255));
            Label(new Rect(r.x + 12f * s, r.y + 3f * s, r.width - 24f * s, 30f * s), "Проверить телефоны", heading, 19, 1f);
            Label(new Rect(r.x + 12f * s, r.y + 31f * s, r.width - 24f * s, 23f * s), $"Лабораторная № {lesson}  ·  Нажмите ЛКМ", small, 13, .85f);
            return;
        }

        float time = Elapsed;
        float sweepTime = time - Approach;
        float resultTime = sweepTime - Sweep;
        if (sweepTime >= 0 && resultTime < .25f && phones.Count > 0)
        {
            int current = Mathf.Min(Mathf.FloorToInt(sweepTime / Step), phones.Count - 1);
            // A single active label is attached to the current phone, not to a divider.
            int i = current;
            {
                Bounds bounds = PhoneBounds(phones[i]);
                Vector3 p = camera.WorldToScreenPoint(bounds.center + tray.up * (bounds.extents.y + .018f));
                if (p.z > camera.nearClipPlane && p.x >= 0 && p.x <= Screen.width && p.y >= 0 && p.y <= Screen.height)
                {
                float pop = i == current ? 1f + .20f * Mathf.Sin(Mathf.Clamp01((sweepTime - i * Step) / .20f) * Mathf.PI) : .82f;
                float size = 32f * s * pop;
                Rect r = new(p.x - size / 2, Screen.height - p.y - size / 2, size, size);
                Panel(r, i == current ? new Color32(46, 132, 119, 250) : new Color32(19, 40, 48, 190));
                Label(r, (i + 1).ToString(), marker, Mathf.RoundToInt(21 * pop), 1f);
                }
            }
        }
        if (resultTime >= 0 && resultTime < Result)
        {
            float fade = Smooth(resultTime / .22f) * Smooth((Result - resultTime) / .35f);
            float pop = Mathf.Lerp(.74f, 1f, Smooth(resultTime / .33f)) + .07f * Mathf.Sin(Mathf.Clamp01(resultTime / .42f) * Mathf.PI);
            float w = Mathf.Min(290f * s * pop, Screen.width - 20f), h = 142f * s * pop;
            Rect r = new((Screen.width - w) * .5f, (Screen.height - h) * .5f, w, h);
            Panel(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, .15f * fade));
            Panel(r, new Color(.06f, .12f, .16f, .90f * fade));
            Panel(new Rect(r.x, r.y, r.width, 3f * s), new Color(.4f, .86f, .76f, fade));
            Label(new Rect(r.x, r.y + h * .08f, r.width, h * .23f), session.MissingPhoneCount > 0 ? $"Телефонов студентов: {phones.Count} из {session.PresentCount}" : "Студенческие телефоны сданы", heading, 18, fade);
            Label(new Rect(r.x, r.y + h * .27f, r.width, h * .53f), phones.Count.ToString(), number, Mathf.RoundToInt(60 * pop), fade);
            if (teacherPhoneModel != null)
                Label(new Rect(r.x, r.y + h * .80f, r.width, h * .15f), "+ телефон преподавателя", small, 13, fade);
        }
    }

    private void EnsureStyles()
    {
        if (small != null) return;
        small = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter };
        heading = new GUIStyle(small) { fontStyle = FontStyle.Bold };
        marker = new GUIStyle(heading);
        number = new GUIStyle(heading);
    }

    private void Label(Rect r, string text, GUIStyle style, int size, float alpha)
    {
        Color old = GUI.color;
        style.fontSize = Mathf.Max(10, Mathf.RoundToInt(size * Scale));
        style.normal.textColor = new Color(.94f, .99f, .98f, 1f);
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.Label(r, text, style);
        GUI.color = old;
    }

    private static void Panel(Rect r, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
