using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One state per physical workstation; room screens and Veyon observe this same state.
public sealed class StudentComputer : MonoBehaviour
{
    public static readonly string[] Activities = {
        "Лабораторная", "Методичка", "Отчёт", "Сдача работы", "Таблица вариантов",
        "ИИ-помощник", "Почта", "Готовый код", "Онлайн-игра", "Рисование", "Безделье"
    };
    private static readonly string[] Applications = {
        "IDE · Program.cs", "Методичка.pdf", "Отчёт.docx", "Google Classroom", "Варианты · Таблица",
        "AI Chat", "Входящие · Почта", "IDE · Solution.cs", "Snake Online", "Paint", "Рабочий стол"
    };
    public int Number { get; private set; }
    public int Activity { get; private set; }
    public float Progress { get; private set; }
    public int Revision { get; private set; }
    public bool IsPresent => Number != 4 && Number != 11;
    internal ClassroomSession.Student Record { get; set; }
    public string StudentName => Names[(Number - 1) % Names.Length];
    public string ComputerName => $"ПК-{Number:00} · {StudentName}";
    public string Application => Applications[Activity];
    public string ActivityName => Activities[Activity];
    private int LabNumber => Record?.Lab ?? 1;
    private string LabTask => LabTasks[Mathf.Clamp(LabNumber - 1, 0, LabTasks.Length - 1)];
    private static readonly string[] LabTasks = { "Обработка массива", "Строки и файлы", "Классы и объекты", "Коллекции", "Итоговая работа" };
    private static readonly string[] Names = { "Иванов", "Петрова", "Смирнов", "Соколова", "Кузнецов", "Попова", "Волков", "Морозова", "Лебедев", "Новикова", "Орлов", "Фёдорова", "Зайцев" };
    private readonly List<StudentScreenView> views = new();
    private System.Random random;
    private float remaining;
    private float duration;
    private float redraw;

    public void Initialize(int number)
    {
        Number = number;
        random = new System.Random(number * 7919);
        ChangeActivity((number - 1) % Activities.Length);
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
        duration = remaining = 22f + (float)random.NextDouble() * 23f;
        Progress = 0f;
    }

    private void Update()
    {
        if (!IsPresent) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            // Productive work remains common, but students occasionally get distracted.
            int next = random.Next(100) < 60 ? random.Next(5) : random.Next(5, Activities.Length);
            if (next == Activity) next = (next + 1) % Activities.Length;
            ChangeActivity(next);
        }
        Progress = 1f - remaining / duration;
        redraw -= Time.deltaTime;
        if (redraw > 0f) return;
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
        int step = Mathf.Clamp((int)(Progress * 5f), 0, 4);
        switch (Activity)
        {
            case 0: return $"Лабораторная № {LabNumber}\n// {LabTask}\nint[] values = {{ 4, 8, 2, 9 }};\n" + new[] { "// Читаю условие…", "int sum = 0;", "foreach (int value in values)", "    sum += value;", "Console.WriteLine(sum);\n> Сборка успешна" }[step];
            case 1: return $"ТРПО · Лабораторная № {LabNumber}\n\nПорядок выполнения\n1. Изучите условие задачи.\n2. Реализуйте алгоритм.\n3. Проверьте результат.\n\nСтраница " + (step + 1) + " / 5";
            case 2: return $"ОТЧЁТ\nЛабораторная работа № {LabNumber}\n\nЦель: изучить тему «{LabTask}».\nХод работы:\n" + new[] { "Создан проект.", "Создан проект. Описаны данные.", "Реализован алгоритм.", "Добавлены результаты проверки.", "Вывод: алгоритм работает верно." }[step];
            case 3: return $"ТРПО / Задания / Лабораторная № {LabNumber}\n\nВложение: lab{LabNumber}.zip\nВложение: Отчёт.pdf\n\n" + (step < 3 ? "Загрузка работы…" : "Работа отправлена на проверку");
            case 4: return $"Группа · Варианты заданий\n\nСтудент          Вариант\n{StudentName}          {Record?.Variant ?? Number}\n\nЛабораторная № {LabNumber}\nЗадание: {LabTask}";
            case 5: return "Вы: Напиши лабораторную за меня.\n\nИИ: Вот готовое решение:\nint sum = values.Sum();\nConsole.WriteLine(sum);\n\n" + (step > 2 ? "Вы: Добавь ещё и отчёт." : "ИИ печатает…");
            case 6: return "Входящие (3)\n\nТема: Лаба готова!\nОт: одногруппник\n\nДержи мой вариант, поменяй имя.\nВложение: solution.zip\n\n" + (step > 2 ? "Вложение скачано" : "Чтение письма…");
            case 7: return "// Готовое решение\nusing System.Linq;\n\nstatic void Main()\n{\n    var result = Solve(input);\n    Console.WriteLine(result);\n}\n\n> Вставлено 148 строк";
            case 8: return "SNAKE ONLINE\n\n" + new[] { "· · · ■ ■ ■ · ·\n· · · · · ■ · ●", "· · · · ■ ■ · ·\n· · · · ■ ■ · ●", "· · · · · · · ·\n· · · ■ ■ ■ ■ ●", "· · · · · · · ■\n· · · · ■ ■ ■ ■", "· · · · · ■ ■ ■\n· · · · · ■ · ·" }[step] + "\n\nСчёт: " + (step * 10 + Number);
            case 9: return "Кисть · 8 px · Цвет: синий\n\n       /\\_/\\\n      ( o.o )\n       > ^ <\n\n" + (step > 2 ? "Рисунок котика готов!" : "Рисую котика…");
            default: return "\n\nНичего не открыто.\n\nЛабораторная не начата.";
        }
    }
}

// The same UI renderer is used on desks, in the overview and in the enlarged view.
internal sealed class StudentScreenView
{
    public RectTransform Root { get; }
    private readonly bool compact;
    private readonly Text title;
    private readonly Text content;
    private readonly Text status;
    private readonly Image progress;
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
            status = ComputerUI.Label(Root, font, "", new Vector2(5, size.y - 20), new Vector2(size.x - 10, 18), 11, new Color32(119, 218, 188, 255));
            progress = ComputerUI.Panel(Root, "Ход занятия", new Vector2(0, size.y - 3), new Vector2(size.x, 3), new Color32(86, 188, 164, 255));
        }
        else if (size.y >= 260f)
        {
            title = ComputerUI.Label(Root, font, "", new Vector2(10, 6), new Vector2(size.x - 20, 38), 30, Color.white);
            content = ComputerUI.Label(Root, font, "", new Vector2(12, 46), new Vector2(size.x - 24, size.y - 92), 25, new Color32(191, 218, 229, 255));
            status = ComputerUI.Label(Root, font, "", new Vector2(10, size.y - 42), new Vector2(size.x - 20, 32), 20, new Color32(119, 218, 188, 255));
            progress = ComputerUI.Panel(Root, "Ход занятия", new Vector2(0, size.y - 4), new Vector2(size.x, 4), new Color32(86, 188, 164, 255));
        }
        else
        {
            title = ComputerUI.Label(Root, font, "", new Vector2(8, 3), new Vector2(size.x - 16, 28), 23, Color.white);
            content = ComputerUI.Label(Root, font, "", new Vector2(10, 32), new Vector2(size.x - 20, size.y - 64), 20, new Color32(191, 218, 229, 255));
            status = ComputerUI.Label(Root, font, "", new Vector2(8, size.y - 31), new Vector2(size.x - 16, 26), 17, new Color32(119, 218, 188, 255));
            progress = ComputerUI.Panel(Root, "Ход занятия", new Vector2(0, size.y - 3), new Vector2(size.x, 3), new Color32(86, 188, 164, 255));
        }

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
    public void Refresh(StudentComputer state)
    {
        Draw(state.IsPresent ? state.Application : "Нет подключения", state.Content(),
            state.IsPresent ? state.ActivityName : "Рабочее место пустует", state.IsPresent ? state.Progress : 0f,
            state.IsPresent ? state.Record?.Note : null);
    }

    public void ShowEvidence(ClassroomSession.Evidence snapshot)
    {
        Draw(snapshot.Application, snapshot.Content, snapshot.ActivityName, snapshot.Progress);
    }

    private void Draw(string application, string body, string activity, float completion, string note = null)
    {
        title.text = application;
        content.text = body;
        status.text = activity;
        progress.rectTransform.sizeDelta = new Vector2(Root.sizeDelta.x * completion, progress.rectTransform.sizeDelta.y);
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
        progress.rectTransform.SetAsLastSibling();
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
