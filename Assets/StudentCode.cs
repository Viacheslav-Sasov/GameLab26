using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

// Pure C# code model: the same exact text is used for live monitors and evidence.
internal static class StudentCode
{
    private static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
    {
        "using", "namespace", "class", "public", "private", "static", "void", "int", "double",
        "string", "bool", "var", "new", "foreach", "in", "for", "while", "if", "else",
        "return", "true", "false", "null", "this", "get", "set", "internal", "readonly",
        "switch", "case", "default", "break", "continue", "do", "try", "catch", "finally", "throw",
        "override", "virtual", "abstract", "sealed", "interface", "struct", "enum", "const", "out", "ref",
        "params", "is", "as", "base", "typeof", "nameof", "long", "float", "decimal", "char",
        "byte", "sbyte", "short", "ushort", "uint", "ulong", "object"
    };
    private static readonly HashSet<string> Types = new HashSet<string>(StringComparer.Ordinal)
    {
        "Console", "File", "ArrayList", "Program", "Student", "Math", "DateTime", "System",
        "List", "Dictionary", "HashSet", "IEnumerable", "IReadOnlyList", "String", "Exception",
        "StringBuilder", "Regex", "Random", "Directory", "Path", "Encoding"
    };
    private static readonly Regex Tokens = new Regex(
        @"/\*[\s\S]*?(?:\*/|$)|//[^\r\n]*|""(?:\\.|[^""\\\r\n])*""?|'(?:\\.|[^'\\\r\n])*'?|\b\d+(?:\.\d+)?\b|[\p{L}_][\p{L}\p{Nd}_]*|[{}();,=.\[\]+\-*/%]",
        RegexOptions.CultureInvariant);

    internal static string Build(int lab, int variant, bool copied, float progress)
    {
        lab = Math.Max(1, Math.Min(5, lab));
        int seed = Math.Abs(variant % 19) + 1;
        string header = "// ЛР " + lab + " · вариант " + variant + "\n";
        string full = header + (lab switch
        {
            1 => "using System;\n\nclass Program\n{\n    static void Main()\n    {\n" +
                 "        int[] values = { " + seed + ", 8, 2, 9 };\n" +
                 "        int sum = 0;\n        foreach (int value in values)\n            sum += value;\n" +
                 "        Console.WriteLine(sum);\n    }\n}",
            2 => "using System;\nusing System.IO;\n\nclass Program\n{\n    static void Main()\n    {\n" +
                 "        string path = \"input" + seed + ".txt\";\n        string text = File.ReadAllText(path);\n" +
                 "        string result = text.Trim();\n        File.WriteAllText(\"result" + variant + ".txt\", result);\n" +
                 "        Console.WriteLine(result);\n    }\n}",
            3 => "using System;\n\nclass Student\n{\n    public string Name = \"Student\";\n    public int Variant = " + variant + ";\n" +
                 "}\n\nclass Program\n{\n    static void Main()\n    {\n        var student = new Student();\n" +
                 "        Console.WriteLine(student.Variant);\n    }\n}",
            4 => "using System;\nusing System.Collections;\n\nclass Program\n{\n    static void Main()\n    {\n" +
                 "        var numbers = new ArrayList();\n        numbers.Add(" + seed + ");\n        numbers.Add(9);\n" +
                 "        numbers.Add(3);\n        numbers.Sort();\n        foreach (int n in numbers)\n            Console.WriteLine(n);\n    }\n}",
            _ => "using System;\n\nclass Program\n{\n    static void Main()\n    {\n" +
                 "        int[] data = { " + seed + ", 7, 12, 4 };\n        double total = 0;\n" +
                 "        foreach (int n in data)\n            total += n;\n        double mean = total / data.Length;\n" +
                 "        Console.WriteLine(mean);\n    }\n}"
        });
        if (copied)
        {
            if (progress < .18f) return header + "using System;\n\n";
            return full;
        }
        float written = Math.Max(0f, Math.Min(1f, progress / .88f));
        // Keep a useful amount of code visible immediately, then append rather than replace.
        int length = Math.Min(full.Length, (int)(full.Length * (.23f + .77f * written)));
        return full.Substring(0, length);
    }

    internal static string Status(int activity, float progress)
    {
        if (activity == 7)
            return progress < .18f ? "Ожидание вставки" : progress >= .94f ? "Сборка успешна" : "Код вставлен из буфера";
        return progress >= .94f ? "Сборка успешна" : progress >= .88f ? "Сборка проекта…" : "Редактирование";
    }

    internal static string Highlight(string code)
    {
        var output = new StringBuilder(code.Length * 3);
        int offset = 0;
        foreach (Match match in Tokens.Matches(code))
        {
            output.Append(code, offset, match.Index - offset);
            string token = match.Value;
            string color = null;
            if (token.StartsWith("//", StringComparison.Ordinal) || token.StartsWith("/*", StringComparison.Ordinal)) color = "#83A879";
            else if (token[0] == '"' || token[0] == '\'') color = "#F2B98D";
            else if (char.IsDigit(token[0])) color = "#B7D998";
            else if (Keywords.Contains(token)) color = "#9CAFFF";
            else if (Types.Contains(token)) color = "#70D2C3";
            else if (char.IsLetter(token[0]) || token[0] == '_')
            {
                int next = match.Index + match.Length;
                while (next < code.Length && code[next] == ' ') next++;
                if (next < code.Length && code[next] == '(') color = "#E3D795";
            }
            if (color == null) output.Append(token);
            else output.Append("<color=").Append(color).Append('>').Append(token).Append("</color>");
            offset = match.Index + match.Length;
        }
        output.Append(code, offset, code.Length - offset);
        return output.ToString();
    }
}
