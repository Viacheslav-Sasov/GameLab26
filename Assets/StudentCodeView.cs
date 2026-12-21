using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Original dark IDE layout: genuine text, not an image of a proprietary application.
internal sealed class StudentCodeView
{
    private static readonly Color32 Background = new(16, 18, 22, 255);
    private static readonly Color32 Chrome = new(29, 33, 41, 255);
    private static readonly Color32 Sidebar = new(22, 25, 31, 255);
    private static readonly Color32 Line = new(46, 53, 65, 255);
    private static readonly Color32 Ink = new(220, 227, 234, 255);
    private static readonly Color32 Muted = new(139, 151, 165, 255);
    private static readonly Color32 Accent = new(109, 183, 187, 255);
    private static Font mono;
    private readonly RectTransform root;
    private readonly Text file, treeFile, code, numbers, status, position;
    private readonly RectTransform scrollThumb;
    private readonly float scrollHeight;
    private readonly int rowCount;
    private string lastBody, lastStatus;
    private int lastActivity = -1;

    public StudentCodeView(Transform parent, Font font, Vector2 size)
    {
        float u = Mathf.Min(size.x / 640f, size.y / 340f);
        bool narrow = size.x <= 210f;
        float top = 32*u, tab = 30*u, bottom = 23*u;
        float left = narrow ? 0f : Mathf.Min(127*u, size.x*.22f);
        float gutter = 33*u, scrollWidth = 5*u;
        float editorTop = top + tab, editorHeight = size.y - editorTop - bottom;
        root = ComputerUI.Panel(parent, "Тёмный редактор C#", Vector2.zero, size, Background).rectTransform;

        ComputerUI.Panel(root, "Панель IDE", Vector2.zero, new Vector2(size.x, top), Chrome);
        Label(root, font, "Visual Studio  ·  C#", 10*u, 0, size.x*.65f, top, 15*u, Ink, TextAnchor.MiddleLeft);
        Label(root, font, "ТРПО", size.x*.72f, 0, size.x*.26f, top, 15*u, Muted, TextAnchor.MiddleRight);
        ComputerUI.Panel(root, "Граница", new Vector2(0, top-1*u), new Vector2(size.x, 1*u), Line);

        if (!narrow)
        {
            ComputerUI.Panel(root, "Проект", new Vector2(0, top), new Vector2(left, size.y-top-bottom), Sidebar);
            Label(root, font, "ПРОЕКТ", 10*u, top+5*u, left-15*u, 23*u, 13*u, Muted, TextAnchor.MiddleLeft);
            Label(root, font, "⌄  Лабораторная", 9*u, top+34*u, left-12*u, 24*u, 13*u, Ink, TextAnchor.MiddleLeft);
            ComputerUI.Panel(root, "Открытый файл", new Vector2(0, top+62*u), new Vector2(left, 24*u), new Color32(35, 46, 52, 255));
            treeFile = Label(root, font, "", 17*u, top+62*u, left-19*u, 24*u, 13*u, Accent, TextAnchor.MiddleLeft);
            Label(root, font, "    Lab.csproj", 9*u, top+90*u, left-12*u, 20*u, 13*u, Muted, TextAnchor.MiddleLeft);
            ComputerUI.Panel(root, "Граница проекта", new Vector2(left-1*u, top), new Vector2(1*u, size.y-top-bottom), Line);
        }

        ComputerUI.Panel(root, "Вкладки", new Vector2(left, top), new Vector2(size.x-left, tab), Chrome);
        float tabWidth = Mathf.Min(158*u, size.x-left);
        ComputerUI.Panel(root, "Активный файл", new Vector2(left, top), new Vector2(tabWidth, tab), Background);
        ComputerUI.Panel(root, "Цвет вкладки", new Vector2(left, top), new Vector2(tabWidth, 2*u), Accent);
        file = Label(root, font, "", left+10*u, top, tabWidth-18*u, tab, 15*u, Ink, TextAnchor.MiddleLeft);
        Label(root, font, "C#", size.x-37*u, top, 28*u, tab, 13*u, Accent, TextAnchor.MiddleCenter);

        ComputerUI.Panel(root, "Номера строк", new Vector2(left, editorTop), new Vector2(gutter, editorHeight), new Color32(19, 22, 27, 255));
        ComputerUI.Panel(root, "Граница номеров", new Vector2(left+gutter-1*u, editorTop), new Vector2(1*u, editorHeight), Line);
        RectTransform viewport = ComputerUI.Rect(root, "Область кода", new Vector2(left, editorTop), new Vector2(size.x-left-scrollWidth, editorHeight));
        viewport.gameObject.AddComponent<RectMask2D>();
        Font codeFont = MonoFont(font);
        float available = size.x-left-gutter-scrollWidth-12*u;
        int px = Mathf.Max(3, Mathf.FloorToInt(Mathf.Min(18*u, available / (46f*.61f))));
        float pad = 5*u;
        rowCount = Mathf.Max(1, Mathf.FloorToInt((editorHeight-2*pad) / (px*1.38f)));
        numbers = Label(viewport, codeFont, "", 0, pad, gutter-5*u, editorHeight-pad, px, Muted, TextAnchor.UpperRight);
        code = Label(viewport, codeFont, "", gutter+7*u, pad, available, editorHeight-pad, px, Ink, TextAnchor.UpperLeft);
        numbers.verticalOverflow = code.verticalOverflow = VerticalWrapMode.Overflow;
        numbers.lineSpacing = code.lineSpacing = 1f;
        code.supportRichText = true;

        scrollHeight = editorHeight;
        ComputerUI.Panel(root, "Полоса прокрутки", new Vector2(size.x-scrollWidth, editorTop), new Vector2(scrollWidth, editorHeight), Chrome);
        scrollThumb = ComputerUI.Panel(root, "Положение просмотра", new Vector2(size.x-scrollWidth, editorTop), new Vector2(scrollWidth, editorHeight), new Color32(75, 87, 98, 255)).rectTransform;

        ComputerUI.Panel(root, "Строка состояния", new Vector2(0, size.y-bottom), new Vector2(size.x, bottom), new Color32(33, 54, 61, 255));
        status = Label(root, font, "", 9*u, size.y-bottom, size.x*.68f, bottom, 13*u, Ink, TextAnchor.MiddleLeft);
        position = Label(root, font, "", size.x*.68f, size.y-bottom, size.x*.30f, bottom, 12*u, Ink, TextAnchor.MiddleRight);
        root.gameObject.SetActive(false);
    }

    private static Font MonoFont(Font fallback)
    {
        if (mono != null) return mono;
        // Use fonts already installed on the operating system, no copying proprietary font files.
        foreach (string candidate in new[] { "Cascadia Mono", "JetBrains Mono", "Consolas", "Courier New", "DejaVu Sans Mono" })
        {
            try
            {
                Font selected = Font.CreateDynamicFontFromOSFont(candidate, 18);
                if (selected != null && selected.HasCharacter('0') && selected.HasCharacter('Ж'))
                {
                    mono = selected;
                    return mono;
                }
                if (selected != null) UnityEngine.Object.Destroy(selected);
            }
            catch (Exception) { }
        }
        return fallback;
    }

    private static Text Label(Transform parent, Font font, string value, float x, float y, float w, float h, float px, Color color, TextAnchor align)
    {
        Text label = ComputerUI.Label(parent, font, value, new Vector2(x, y), new Vector2(Mathf.Max(1,w), Mathf.Max(1,h)), Mathf.Max(3, Mathf.RoundToInt(px)), color);
        label.alignment = align;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        return label;
    }

    public void Hide() => root.gameObject.SetActive(false);

    public void Show(string body, int activity, float progress)
    {
        root.gameObject.SetActive(true);
        string currentStatus = StudentCode.Status(activity, progress);
        if (body == lastBody && currentStatus == lastStatus && activity == lastActivity) return;
        lastBody = body;
        lastStatus = currentStatus;
        lastActivity = activity;
        string filename = activity == 7 ? "Solution.cs" : "Program.cs";
        file.text = filename;
        if (treeFile != null) treeFile.text = "C#  " + filename;
        status.text = currentStatus;
        string[] lines = body.Split('\n');
        int first = Mathf.Max(0, lines.Length-rowCount);
        var gutter = new StringBuilder();
        for (int i = first; i < lines.Length; i++)
        {
            if (i > first) gutter.Append('\n');
            gutter.Append(i+1);
        }
        numbers.text = gutter.ToString();
        code.text = StudentCode.Highlight(string.Join("\n", lines, first, lines.Length-first));
        if (currentStatus == "Редактирование") code.text += "<color=#80D6C9>▏</color>";
        position.text = $"Стр {lines.Length} : {lines[lines.Length-1].Length+1}";
        float size = scrollHeight * Mathf.Min(1f, (float)rowCount / lines.Length);
        scrollThumb.sizeDelta = new Vector2(scrollThumb.sizeDelta.x, size);
        // The scroll track begins immediately below the title and file tab.
        float u = Mathf.Min(root.sizeDelta.x/640f, root.sizeDelta.y/340f);
        float y = -62*u - scrollHeight * first / Mathf.Max(1,lines.Length);
        scrollThumb.anchoredPosition = new Vector2(scrollThumb.anchoredPosition.x, y);
    }
}
