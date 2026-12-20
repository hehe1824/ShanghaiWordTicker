using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ShanghaiWordTicker;

internal static class WordData
{
    private static readonly IReadOnlyList<WordEntry> _items = Load();
    public static IReadOnlyList<WordEntry> Items => _items;
    public static IReadOnlyList<WordCard> Cards { get; } = BuildCards(_items);

    private static IReadOnlyList<WordEntry> Load()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(name => name.EndsWith("Data.words.json", StringComparison.OrdinalIgnoreCase));

            if (resourceName is not null)
            {
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream is not null)
                {
                    var loaded = JsonSerializer.Deserialize<List<WordEntry>>(stream,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    var cleaned = (loaded ?? new List<WordEntry>())
                        .Where(x => x is not null &&
                            !string.IsNullOrWhiteSpace(x.Word) &&
                            !string.IsNullOrWhiteSpace(x.Meaning))
                        .Select(x =>
                        {
                            var pos = NormalizePartOfSpeech(x.PartOfSpeech);
                            var meaning = StripRepeatedPartOfSpeech(NormalizeMeaning(x.Meaning), pos);
                            return new WordEntry(x.Word.Trim(), pos, meaning);
                        })
                        .Where(x => x.Meaning.Length > 0)
                        .DistinctBy(x => $"{x.Word}\u001f{x.PartOfSpeech}\u001f{x.Meaning}",
                            StringComparer.OrdinalIgnoreCase)
                        .OrderBy(x => x.Word, StringComparer.OrdinalIgnoreCase)
                        .ToArray();

                    if (cleaned.Length >= 6000) return cleaned;
                    System.Diagnostics.Trace.TraceError($"上海高中英语词库条目不足：清洗后仅 {cleaned.Length} 条，要求至少 6000 条。");
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceError($"上海高中英语词库加载失败，将使用内置备用词库：{ex}");
        }

        System.Diagnostics.Trace.TraceError("上海高中英语词库资源缺失或无效，将使用内置备用词库（仅少量词条）。");
        return new[]
        {
            new WordEntry("abandon", "v.", "放弃；抛弃；遗弃"),
            new WordEntry("abstract", "adj.", "抽象的；理论上的"),
            new WordEntry("abstract", "n.", "摘要；概要；抽象概念"),
            new WordEntry("accommodate", "v.", "容纳；适应；迁就"),
            new WordEntry("advocate", "n.", "倡导者；拥护者"),
            new WordEntry("advocate", "v.", "提倡；主张；拥护"),
            new WordEntry("ambiguous", "adj.", "模棱两可的；含糊不清的"),
            new WordEntry("anticipate", "v.", "预期；预料；先于……行动"),
            new WordEntry("arbitrary", "adj.", "任意的；武断的"),
            new WordEntry("assess", "v.", "评估；评价；估算"),
            new WordEntry("coherent", "adj.", "连贯的；条理清楚的"),
            new WordEntry("coincide", "v.", "同时发生；相符；一致"),
            new WordEntry("complement", "n.", "补充物；补足语"),
            new WordEntry("complement", "v.", "补充；补足；与……相配"),
            new WordEntry("constitute", "v.", "构成；组成；被视为"),
            new WordEntry("constraint", "n.", "限制；约束；制约因素"),
            new WordEntry("controversial", "adj.", "有争议的"),
            new WordEntry("deduce", "v.", "推论；演绎；推断"),
            new WordEntry("deteriorate", "v.", "恶化；退化"),
            new WordEntry("discriminate", "v.", "区别；辨别；歧视"),
            new WordEntry("empirical", "adj.", "以观察或实验为依据的"),
            new WordEntry("inevitable", "adj.", "不可避免的；必然的"),
            new WordEntry("integrity", "n.", "正直；诚实；完整"),
            new WordEntry("substantial", "adj.", "大量的；实质性的；重要的"),
            new WordEntry("subtle", "adj.", "微妙的；细微的；难以察觉的"),
            new WordEntry("undermine", "v.", "逐渐削弱；暗中破坏")
        };
    }

    private static string NormalizePartOfSpeech(string? value)
    {
        var pos = (value ?? string.Empty).Trim().ToLowerInvariant();
        if (pos is "a." or "a") return "adj.";
        if (pos is "ad." or "ad") return "adv.";
        if (pos is "vt." or "vt" or "vi." or "vi" or "v") return "v.";
        if (pos.Length > 0 && !pos.EndsWith('.')) pos += ".";
        return pos;
    }

    private static string NormalizeMeaning(string value) =>
        string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string StripRepeatedPartOfSpeech(string meaning, string pos)
    {
        if (string.IsNullOrWhiteSpace(pos)) return meaning;
        var token = Regex.Escape(pos.TrimEnd('.'));
        return Regex.Replace(meaning, $"^{token}\\.\\s*", string.Empty,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Trim();
    }

    private static IReadOnlyList<WordCard> BuildCards(IReadOnlyList<WordEntry> items) =>
        items.GroupBy(x => x.Word, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var definitions = group
                    .GroupBy(x => NormalizePartOfSpeech(x.PartOfSpeech), StringComparer.OrdinalIgnoreCase)
                    .Select(posGroup =>
                    {
                        var meanings = posGroup
                            .SelectMany(x => Regex.Split(
                                StripRepeatedPartOfSpeech(x.Meaning, posGroup.Key), "[；;，,]"))
                            .Select(x => Regex.Replace(x.Trim(), @"\s+", " "))
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .GroupBy(x => Regex.Replace(x, @"[，,。.!！？?\s]", ""),
                                StringComparer.OrdinalIgnoreCase)
                            .Select(x => x.First())
                            .ToArray();
                        if (meanings.Length == 0) return null;
                        var text = string.Join("；", meanings);
                        return string.IsNullOrWhiteSpace(posGroup.Key) ? text : $"{posGroup.Key} {text}";
                    })
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToArray();

                return new WordCard(group.First().Word, string.Join(Environment.NewLine, definitions!));
            })
            .OrderBy(x => x.Word, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

internal sealed record WordCard(string Word, string Meaning);
