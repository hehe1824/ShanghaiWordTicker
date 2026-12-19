using System.Reflection;
using System.Text.Json;

namespace ShanghaiWordTicker;

internal static class WordData
{
    private static readonly IReadOnlyList<WordEntry> _items = Load();
    public static IReadOnlyList<WordEntry> Items => _items;

    private static IReadOnlyList<WordEntry> Load()
    {
        // Embed the vocabulary so loading does not depend on the host's extraction path.
        try
        {
            using var stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("ShanghaiWordTicker.Data.words.json");
            if (stream is not null)
            {
                var items = JsonSerializer.Deserialize<List<WordEntry>>(stream);
                if (items is { Count: > 0 }) return items;
            }
        }
        catch
        {
            // Use the fallback vocabulary if the embedded resource cannot be read.
        }

        return new[]
        {
            new WordEntry("abandon", "v.", "放弃；抛弃；遗弃"),
            new WordEntry("ability", "n.", "能力；才能"),
            new WordEntry("absorb", "v.", "吸收；理解；使全神贯注"),
            new WordEntry("achieve", "v.", "实现；达到；取得"),
            new WordEntry("advantage", "n.", "优势；有利条件"),
            new WordEntry("affect", "v.", "影响；使感动"),
            new WordEntry("although", "conj.", "虽然；尽管"),
            new WordEntry("ancient", "adj.", "古代的；古老的"),
            new WordEntry("approach", "n./v.", "方法；接近；处理"),
            new WordEntry("attitude", "n.", "态度；看法"),
            new WordEntry("available", "adj.", "可获得的；有空的"),
            new WordEntry("benefit", "n./v.", "益处；使受益"),
            new WordEntry("challenge", "n./v.", "挑战；向……挑战"),
            new WordEntry("circumstance", "n.", "情况；环境"),
            new WordEntry("communicate", "v.", "交流；沟通；传达"),
            new WordEntry("community", "n.", "社区；群体"),
            new WordEntry("consider", "v.", "考虑；认为"),
            new WordEntry("contribute", "v.", "贡献；促成；投稿"),
            new WordEntry("culture", "n.", "文化；文明"),
            new WordEntry("decision", "n.", "决定；决策"),
            new WordEntry("develop", "v.", "发展；培养；开发"),
            new WordEntry("education", "n.", "教育；培养"),
            new WordEntry("effect", "n.", "影响；效果；结果"),
            new WordEntry("environment", "n.", "环境；周围状况"),
            new WordEntry("experience", "n./v.", "经验；经历；体验"),
            new WordEntry("experiment", "n./v.", "实验；试验"),
            new WordEntry("familiar", "adj.", "熟悉的；常见的"),
            new WordEntry("freedom", "n.", "自由；自主"),
            new WordEntry("government", "n.", "政府；治理"),
            new WordEntry("individual", "n./adj.", "个人；个体的"),
            new WordEntry("influence", "n./v.", "影响；作用；影响某人"),
            new WordEntry("knowledge", "n.", "知识；学问"),
            new WordEntry("opportunity", "n.", "机会；时机"),
            new WordEntry("ordinary", "adj.", "普通的；平常的"),
            new WordEntry("particular", "adj.", "特定的；特别的"),
            new WordEntry("performance", "n.", "表现；表演；性能"),
            new WordEntry("perspective", "n.", "观点；角度；远景"),
            new WordEntry("population", "n.", "人口；种群"),
            new WordEntry("pressure", "n./v.", "压力；压迫"),
            new WordEntry("prevent", "v.", "阻止；预防"),
            new WordEntry("purpose", "n.", "目的；意图"),
            new WordEntry("realize", "v.", "意识到；实现"),
            new WordEntry("relationship", "n.", "关系；联系"),
            new WordEntry("require", "v.", "需要；要求"),
            new WordEntry("resource", "n.", "资源；资料"),
            new WordEntry("responsibility", "n.", "责任；职责"),
            new WordEntry("significant", "adj.", "重要的；显著的"),
            new WordEntry("solution", "n.", "解决办法；答案"),
            new WordEntry("technology", "n.", "技术；工艺"),
            new WordEntry("traditional", "adj.", "传统的；惯例的"),
            new WordEntry("various", "adj.", "各种各样的；不同的")
        };
    }
}
