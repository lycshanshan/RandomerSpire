using System.Text.Json;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace RandomerSpire;

internal sealed class TagTable
{
    private sealed record Tag(int Id, string Name, string Type, int Weight);
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly Dictionary<string, int[]> _cards = new(StringComparer.Ordinal);
    private readonly double[] _weights;
    private readonly bool[] _general;

    public int TagCount => _weights.Length;
    public int CardCount => _cards.Count;

    public static TagTable Load(string definitions, string assignments) =>
        new(Read<Tag[]>(definitions), Read<Dictionary<string, int[]>>(assignments));

    private static T Read<T>(string path) where T : class
    {
        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Options) ?? throw new InvalidDataException($"{path} 内容为空。");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"{Path.GetFileName(path)} 第 {e.LineNumber + 1} 行数据格式有误。", e);
        }
    }

    private TagTable(Tag[] tags, Dictionary<string, int[]> assignments)
    {
        if (tags.Length == 0 || assignments.Count == 0)
            throw new InvalidDataException("标签定义或卡牌标签表为空。");
        var index = new Dictionary<int, int>();
        _weights = new double[tags.Length];
        _general = new bool[tags.Length];
        for (int i = 0; i < tags.Length; i++)
        {
            var tag = tags[i];
            if (tag == null || tag.Id <= 0 || !index.TryAdd(tag.Id, i) || tag.Weight is < 1 or > 100 ||
                string.IsNullOrWhiteSpace(tag.Type) || string.IsNullOrWhiteSpace(tag.Name))
                throw new InvalidDataException($"第 {i + 1} 个标签的编号、名称、类型或权重有误。");
            _general[i] = tag.Type == "通用";
            _weights[i] = tag.Weight / 100.0 * (_general[i] ? 0.1 : 1);
        }

        foreach (var (id, ids) in assignments)
        {
            if (!id.StartsWith("CARD.", StringComparison.Ordinal) || id.Length == 5 || ids == null)
                throw new InvalidDataException($"卡牌标注格式有误：{id}。");
            var indices = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                if (!index.TryGetValue(ids[i], out indices[i]) || Array.IndexOf(ids, ids[i], 0, i) >= 0)
                    throw new InvalidDataException($"{id} 的标签编号 {ids[i]} 重复或未定义。");
            }
            _cards.Add(id[5..], indices);
        }
    }

    public double[] Measure(IEnumerable<CardModel> deck)
    {
        var scores = new double[TagCount];
        int count = 0;
        foreach (var card in deck)
        {
            if (card.Rarity is CardRarity.Basic or CardRarity.Curse or CardRarity.Status or CardRarity.Token)
                continue;
            count++;
            if (_cards.TryGetValue(card.Id.Entry, out var tags))
                foreach (int tag in tags)
                    scores[tag]++;
        }

        double threshold = Math.Max(4, count / 4.0);
        for (int i = 0; i < scores.Length; i++)
            scores[i] = _weights[i] * Math.Min(1, scores[i] / threshold);
        return scores;
    }

    public (double Score, bool Protected) Match(CardModel card, double[] scores)
    {
        if (!_cards.TryGetValue(card.Id.Entry, out var tags) || tags.Length == 0)
            return (0, true);

        Span<double> values = tags.Length <= 16 ? stackalloc double[tags.Length] : new double[tags.Length];
        bool general = true;
        for (int i = 0; i < tags.Length; i++)
        {
            values[i] = scores[tags[i]];
            general &= _general[tags[i]];
        }

        values.Sort();
        double score = values[^1];
        double factor = 0.25;
        for (int i = values.Length - 2; i >= 0; i--)
        {
            score += factor * values[i];
            factor *= 0.5;
        }
        return (score, general);
    }
}
