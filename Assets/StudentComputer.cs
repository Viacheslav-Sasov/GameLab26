using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One state per physical workstation; room screens and Veyon observe this same state.
public sealed class StudentComputer : MonoBehaviour
{
    public static readonly string[] Activities = {
        "Лабораторная", "Методичка", "Отчёт", "Сдача работы", "Таблица вариантов",
        "ИИ-помощник", "Почта", "Готовый код", "Онлайн-игра", "Рисование", "Безделье",
        "Попытка сдачи", "Лабораторная не выполнена"
    };
    private static readonly string[] Applications = {
        "Visual Studio · Program.cs", "Методичка.pdf", "Отчёт.docx", "Google Classroom", "Варианты · Таблица",
        "Google · ИИ", "Входящие · Почта", "Visual Studio · Solution.cs", "Snake Online", "Рисование", "Рабочий стол",
        "Проверка работы", "Лабораторная · Не выполнена"
    };
    public int Number { get; private set; }
    internal const int Waiting = -1;
    public int Activity { get; private set; } = Waiting;
    private int activeLab;
    public float Progress { get; private set; }
    public int Revision { get; private set; }
    public bool IsPresent => Number != 4 && Number != 11;
    internal Vector3 SeatPosition { get; set; }
    internal ClassroomSession.Student Record { get; set; }
    public string StudentName => Roster[Number - 1].Name;
    internal bool UsesLongHair => Roster[Number - 1].LongHair;
    public string ComputerName => $"ПК-{Number:00} · {StudentName}";
    public string Application => Activity == Waiting ? "Задания" : Activity == 4
        ? $"ЛР №{LabNumber} · Вариант {Record?.Variant ?? Number}"
        : Applications[Activity];
    public string ActivityName => Activity == Waiting ? "Ожидание" : Activities[Activity];
    private int LabNumber => Record?.Lab ?? 0;
    private string LabTask => LabTasks[Mathf.Clamp(LabNumber - 1, 0, LabTasks.Length - 1)];
    private static readonly string[] LabTasks = { "Обработка массива", "Строки и файлы", "Классы и объекты", "Коллекции", "Итоговая работа" };
    internal static readonly (string Name, bool LongHair)[] Roster =
    {
        ("Шинкарёва Софья", true),
        ("Молош Кирилл", false),
        ("Найдун Богдан", false),
        ("Наумик Диана", true),
        ("Пицевич Роман", false),
        ("Поляков Глеб", false),
        ("Прутков Ян", false),
        ("Пунтус Кирилл", false),
        ("Сасов Вячеслав", false),
        ("Тарасик Дарья", true),
        ("Федай Захар", false),
        ("Чинокалов Евгений", false),
        ("Шавлюк Егор", false),
        ("Марцова Ульяна", true),
        ("Ярмак Татьяна", true)
    };

    // Assign the complete roster to the available places once per game.
    // Places 4 and 11 remain empty; two more students have no assigned PC.
    internal static void ShuffleRoster()
    {
        var rng = new System.Random();
        for (int i = Roster.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (Roster[i], Roster[j]) = (Roster[j], Roster[i]);
        }
    }
    private readonly List<StudentScreenView> views = new();
    private System.Random random;
    private float remaining;
    private float duration;
    private float redraw;
    private int lastPenalty;

    public void Initialize(int number)
    {
        Number = number;
        random = new System.Random(number * 7919);
    }

    internal void Observe(StudentScreenView screen)
    {
        views.Add(screen);
        screen.Refresh(this);
    }

    private void ChangeActivity(int activity)
    {
        Revision++;
        Activity = activity;
        duration = remaining = StudentActivityRules.Duration(random);
        Progress = 0f;
    }

    internal void ResumeCoursework()
    {
        ChangeActivity(0);
        RefreshScreens();
    }

    private void Update()
    {
        if (!IsPresent) return;
        if (activeLab != LabNumber)
        {
            activeLab = LabNumber;
            lastPenalty = Record.ExtraVariants;
            ChangeActivity(activeLab == 0 ? Waiting : 4);
            remaining = duration = 4f + Number * .35f;
            RefreshScreens();
        }
        if (activeLab == 0 || Record.Locked) return;
        if (Record.ExtraVariants > lastPenalty)
            ChangeActivity(StudentActivityRules.RecoveryActivity(random, Activity));
        lastPenalty = Record.ExtraVariants;
        remaining -= Time.deltaTime;
        if (remaining <= 0f)
            ChangeActivity(StudentActivityRules.NextActivity(random, Activity));
        Progress = 1f - remaining / duration;
        redraw -= Time.deltaTime;
        if (redraw > 0f) return;
        RefreshScreens();
    }

    internal void RefreshScreens()
    {
        redraw = 0.5f;
        for (int i = views.Count - 1; i >= 0; i--)
        {
            if (views[i].Root == null) views.RemoveAt(i);
            else if (views[i].Root.gameObject.activeInHierarchy) views[i].Refresh(this);
        }
    }

    public string Content()
    {
        if (!IsPresent) return "Нет подключения\n\nРабочее место пустует.\nМонитор выключен.";
        if (Activity == Waiting) return "Ожидание начала лабораторной работы";
        int step = Mathf.Clamp((int)(Progress * 5f), 0, 4);
        switch (Activity)
        {
            case 0: return StudentCode.Build(LabNumber, Record?.Variant ?? Number, false, Progress);
            case 1: return $"ТРПО · Лабораторная № {LabNumber}\n\nПорядок выполнения\n1. Изучите условие задачи.\n2. Реализуйте алгоритм.\n3. Проверьте результат.\n\nСтраница " + (step + 1) + " / 5";
            case 2: return $"ОТЧЁТ\nЛабораторная работа № {LabNumber}\n\nЦель: изучить тему «{LabTask}».\nХод работы:\n" + new[] { "Создан проект.", "Создан проект. Описаны данные.", "Реализован алгоритм.", "Добавлены результаты проверки.", "Вывод: алгоритм работает верно." }[step];
            case 3: return $"ТРПО / Задания / Лабораторная № {LabNumber}\n\nВложение: lab{LabNumber}.zip\nВложение: Отчёт.pdf\n\n" + (step < 3 ? "Загрузка работы…" : "Работа отправлена на проверку");
            case 4: return $"Группа · Варианты заданий\n\nСтудент          Вариант\n{StudentName}          {Record?.Variant ?? Number}\n\nЛабораторная № {LabNumber}\nЗадание: {LabTask}";
            case 5: return "Вы: Напиши лабораторную за меня.\n\nИИ: Вот готовое решение:\nint sum = values.Sum();\nConsole.WriteLine(sum);\n\n" + (step > 2 ? "Вы: Добавь ещё и отчёт." : "ИИ печатает…");
            case 6: return "Входящие (3)\n\nТема: Лаба готова!\nОт: одногруппник\n\nДержи мой вариант, поменяй имя.\nВложение: solution.zip\n\n" + (step > 2 ? "Вложение скачано" : "Чтение письма…");
            case 7: return StudentCode.Build(LabNumber, Record?.Variant ?? Number, true, Progress);
            case 8: return "SNAKE ONLINE\n\n" + new[] { "· · · ■ ■ ■ · ·\n· · · · · ■ · ●", "· · · · ■ ■ · ·\n· · · · ■ ■ · ●", "· · · · · · · ·\n· · · ■ ■ ■ ■ ●", "· · · · · · · ■\n· · · · ■ ■ ■ ■", "· · · · · ■ ■ ■\n· · · · · ■ · ·" }[step] + "\n\nСчёт: " + (step * 10 + Number);
            case 9: return "Кисть · 8 px · Цвет: синий\n\n       /\\_/\\\n      ( o.o )\n       > ^ <\n\n" + (step > 2 ? "Рисунок котика готов!" : "Рисую котика…");
            case 11: return $"Лабораторная № {LabNumber}\n\nПопытка отправить отчёт…\n" + (step > 2 ? "Файл не приложен. Повторите отправку." : "Проверка вложений…");
            case 12: return $"Лабораторная № {LabNumber}\n\nЗадание: {LabTask}\n\nВыполнено: 0%\nРабота не сдана.";
            default: return "\n\nНичего не открыто.\n\nСтудент бездействует.";
        }
    }
}

// The same UI renderer is used on desks, in the overview and in the enlarged view.
internal sealed class StudentScreenView
{
    // Visible desktop area in source pixels, excluding remote-access and account bars.
    private sealed class Frame
    {
        private readonly string path;
        private readonly int top, bottom, right;
        private Texture2D texture;
        public Frame(string name, int top, int bottom, int right = 0)
        {
            path = "StudentScreens/" + name;
            this.top = top;
            this.bottom = bottom;
            this.right = right;
        }

        public bool Display(RawImage image, Vector2 area)
        {
            if (!texture) texture = Resources.Load<Texture2D>(path);
            if (!texture) return false;
            Vector2 size = new(texture.width - right, texture.height - top - bottom);
            image.texture = texture;
            image.uvRect = new Rect(0, (float)bottom / texture.height, size.x / texture.width, size.y / texture.height);
            size *= Mathf.Min(area.x / size.x, area.y / size.y);
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = new Vector2((area.x - size.x) / 2, (size.y - area.y) / 2);
            return true;
        }
    }

    private static readonly Frame[] Ai =
    {
        new("AiPrompt", 24, 28), new("AiReport", 47, 0, 57), new("AiSpec", 25, 0),
        new("AiUml", 46, 34), new("AiPayment", 23, 26), new("AiAgile", 16, 19)
    };
    private static readonly Frame[] Mischief =
    {
        new("Paint", 23, 27)
    };

    private static Frame[] Series(string prefix, int count, int top)
    {
        var frames = new Frame[count];
        for (int i = 0; i < count; i++)
            frames[i] = new Frame(prefix + (i + 1), top, 44);
        return frames;
    }

    private static readonly Frame[] Manual = Series("Manual", 6, 84);
    private static readonly Frame[] Report = Series("Report", 2, 40);
    private static readonly Frame[] Submit = Series("Submit", 6, 84);
    private static readonly Frame[] Variants = Series("Variants", 3, 84);
    private static readonly Frame[] Mail = Series("Mail", 2, 84);
    private static readonly Frame[] Games = Series("Games", 4, 84);
    private readonly RawImage desktop;
    private readonly StudentCodeView codeEditor;

    // Evidence stores the same station and revision as the live view.
    private static Frame SelectFrame(int activity, int station, int revision)
    {
        Frame[] frames = activity switch
        {
            1 => Manual, 2 => Report, 3 => Submit, 4 => Variants,
            5 => Ai, 6 => Mail, 8 => Games, 9 => Mischief,
            _ => null
        };
        return frames == null ? null : frames[(station + revision - 2) % frames.Length];
    }

    public RectTransform Root { get; }
    private readonly bool compact;
    private readonly Text title;
    private readonly Text content;
    private readonly Image noteFrame;
    private readonly Text noteTitle;
    private readonly Text noteBody;
    public StudentScreenView(Transform parent, Font font, Vector2 position, Vector2 size, bool compact)
    {
        this.compact = compact;
        Root = ComputerUI.Panel(parent, "Экран ученика", position, size, new Color32(22, 30, 43, 255)).rectTransform;
        if (compact)
        {
            title = ComputerUI.Label(Root, font, "", new Vector2(5, 2), new Vector2(size.x - 10, 18), 13, Color.white);
            content = ComputerUI.Label(Root, font, "", new Vector2(6, 20), new Vector2(size.x - 12, size.y - 42), 11, new Color32(191, 218, 229, 255));
        }
        else if (size.y >= 260f)
        {
            title = ComputerUI.Label(Root, font, "", new Vector2(10, 6), new Vector2(size.x - 20, 38), 30, Color.white);
            content = ComputerUI.Label(Root, font, "", new Vector2(12, 46), new Vector2(size.x - 24, size.y - 92), 25, new Color32(191, 218, 229, 255));
        }
        else
        {
            title = ComputerUI.Label(Root, font, "", new Vector2(8, 3), new Vector2(size.x - 16, 28), 23, Color.white);
            content = ComputerUI.Label(Root, font, "", new Vector2(10, 32), new Vector2(size.x - 20, size.y - 64), 20, new Color32(191, 218, 229, 255));
        }

        desktop = ComputerUI.Rect(Root, "Рабочий стол", Vector2.zero, size).gameObject.AddComponent<RawImage>();
        desktop.raycastTarget = false;
        desktop.enabled = false;
        codeEditor = new StudentCodeView(Root, font, size);

        // The written remark lives in a frame on this single screen only.
        Vector2 framePosition;
        Vector2 frameSize;
        int noteTitleSize, noteBodySize;
        if (compact)
        {
            framePosition = new Vector2(4, size.y - 34);
            frameSize = new Vector2(size.x - 8, 30);
            noteTitleSize = 10;
            noteBodySize = 10;
        }
        else if (size.y >= 260f)
        {
            framePosition = new Vector2(12, 52);
            frameSize = new Vector2(size.x - 24, Mathf.Min(size.y - 108f, 210f));
            noteTitleSize = 18;
            noteBodySize = 20;
        }
        else
        {
            framePosition = new Vector2(8, 32);
            frameSize = new Vector2(size.x - 16, size.y - 72);
            noteTitleSize = 16;
            noteBodySize = 15;
        }
        noteFrame = ComputerUI.Panel(Root, "Замечание преподавателя", framePosition, frameSize, new Color32(186, 106, 44, 255));
        float inset = compact ? 2f : 3f;
        RectTransform paper = ComputerUI.Panel(noteFrame.transform, "Текст замечания", new Vector2(inset, inset),
            frameSize - new Vector2(inset * 2f, inset * 2f), new Color32(255, 247, 231, 255)).rectTransform;
        noteTitle = ComputerUI.Label(paper, font, "Замечание преподавателя", new Vector2(compact ? 4 : 8, compact ? 1 : 4),
            new Vector2(frameSize.x - (compact ? 16 : 28), compact ? 16 : 24), compact ? 10 : noteTitleSize, new Color32(158, 82, 28, 255));
        noteBody = ComputerUI.Label(paper, font, "", new Vector2(compact ? 4 : 8, compact ? 18 : 30),
            new Vector2(frameSize.x - (compact ? 16 : 28), frameSize.y - (compact ? 24 : 40)), noteBodySize, new Color32(62, 42, 24, 255));
        noteFrame.gameObject.SetActive(false);
    }
    private Image lockPanel;
    private static Texture2D lockIcon;

    private static Texture2D CreateLockIcon()
    {
        const int n = 256;
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, true)
            { name = "Блокировка ПК", wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[n * n];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = Mathf.Abs(i % n - 127.5f);
            float y = i / n;
            float ring = new Vector2(x, Mathf.Max(0, y - 164)).magnitude;
            Color color = Color.clear;
            if (y >= 130 && ring >= 40 && ring <= 62)
                color = Color.Lerp(Color.gray, Color.white, 1 - Mathf.Abs(ring - 51) / 11);
            float corner = new Vector2(Mathf.Max(0, x - 76), Mathf.Max(0, Mathf.Abs(y - 80) - 48)).magnitude;
            if (corner <= 12)
            {
                color = Color.Lerp(new Color32(206, 126, 16, 255), new Color32(255, 215, 83, 255), (y - 20) / 120);
                if (new Vector2(x, y - 94).magnitude < 17 || (y >= 49 && y < 94 && x < 8 + (94 - y) * .12f))
                    color = new Color32(35, 29, 20, 255);
            }
            pixels[i] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    public void Refresh(StudentComputer state)
    {
        if (state.Record?.Locked == true)
        {
            if (!lockPanel)
            {
                Vector2 area = Root.sizeDelta;
                lockPanel = ComputerUI.Panel(Root, "ПК заблокирован", Vector2.zero, area, Color.black);
                Vector2 size = Vector2.one * Mathf.Min(area.x, area.y) * .48f;
                var icon = ComputerUI.Rect(lockPanel.transform, "Замок", (area - size) / 2, size).gameObject.AddComponent<RawImage>();
                if (!lockIcon) lockIcon = CreateLockIcon();
                icon.texture = lockIcon;
                icon.raycastTarget = false;
            }
            lockPanel.gameObject.SetActive(true);
            lockPanel.transform.SetAsLastSibling();
            return;
        }
        if (lockPanel) lockPanel.gameObject.SetActive(false);
        Draw(state.IsPresent ? state.Application : "Нет подключения", state.Content(), state.Activity,
            state.IsPresent ? SelectFrame(state.Activity, state.Number, state.Revision) : null,
            state.Progress, state.IsPresent ? state.Record?.Note : null);
    }

    public void ShowEvidence(ClassroomSession.Evidence snapshot)
    {
        Draw(snapshot.Application, snapshot.Content, snapshot.Activity,
            SelectFrame(snapshot.Activity, snapshot.StudentIndex + 1, snapshot.Revision), snapshot.Progress);
    }

    private void Draw(string application, string body, int activity, Frame frame, float progress, string note = null)
    {
        if ((activity == 0 || activity == 7) && application != "Нет подключения")
        {
            desktop.enabled = title.enabled = content.enabled = false;
            codeEditor.Show(body, activity, progress);
            ShowNote(note);
            return;
        }
        codeEditor.Hide();
        float header = activity == 4 ? title.rectTransform.sizeDelta.y - title.rectTransform.anchoredPosition.y : 0f;
        bool showDesktop = frame != null && frame.Display(desktop, Root.sizeDelta - Vector2.up * header);
        if (showDesktop) desktop.rectTransform.anchoredPosition -= Vector2.up * header;
        desktop.enabled = showDesktop;
        title.enabled = !showDesktop || activity == 4;
        content.enabled = !showDesktop;
        title.text = application;
        content.text = body;
        ShowNote(note);
    }

    private void ShowNote(string note)
    {
        bool visible = !string.IsNullOrEmpty(note);
        noteFrame.gameObject.SetActive(visible);
        if (!visible) return;
        noteBody.gameObject.SetActive(!compact);
        noteBody.text = compact ? "" : note;
        noteFrame.rectTransform.SetAsLastSibling();
    }
}

internal static class ComputerUI
{
    public static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(position.x, -position.y);
        rect.sizeDelta = size;
        return rect;
    }
    public static Image Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        Image image = Rect(parent, name, position, size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
    public static Text Label(Transform parent, Font font, string text, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        Text label = Rect(parent, text, position, size).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = fontSize;
        label.text = text;
        label.color = color;
        label.alignment = TextAnchor.UpperLeft;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.raycastTarget = false;
        return label;
    }
}
