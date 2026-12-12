using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace RandomerSpire;

internal static class CardSelection
{
    private readonly record struct Odds(double Weight, double Minimum);

    private static (double Factor, double Floor) Parameters(Strength level) => level switch
    {
        Strength.Low => (0.5, 0.93),
        Strength.Medium => (1.25, 0.90),
        Strength.High => (2.5, 0.85),
        Strength.ExtraHigh => (5, 0.75),
        Strength.Ultra => (10, 0.60),
        _ => throw new ArgumentOutOfRangeException(nameof(level))
    };

    internal static bool Supports(Player player) =>
        player.Character is Ironclad or Silent or Regent or Necrobinder or Defect or Fool
        && player.RunState.GameMode is GameMode.Standard or GameMode.Dread or GameMode.Blitz
        && player.RunState.Players.Count == 1
        && RunManager.Instance.DailyTime == null
        && RunManager.Instance.NetService?.Type == NetGameType.Singleplayer;

    public static CardModel? Transform(Rng rng, IEnumerable<CardModel> source, CardModel original, bool inCombat) =>
        inCombat ? rng.NextItem(source) : Pick(rng, source, original.Owner);

    public static CardModel? Pick(Rng rng, IEnumerable<CardModel> source, Player player)
    {
        if (!Entry.Enabled || Settings.Data is not { } table || !Supports(player))
            return rng.NextItem(source);

        var pool = source as CardModel[] ?? source.ToArray();
        if (pool.Length <= 1)
            return rng.NextItem(pool);

        // 复用原版这一次抽取，按原始落点确定混合牌池中的稀有度。
        double position = rng.NextDouble() * pool.Length;
        int index = (int)position;
        var selected = pool[index];
        if (selected.Rarity is CardRarity.Curse or CardRarity.Status or CardRarity.Basic or CardRarity.Token)
            return selected;

        // 把同稀有度的区间依次拼接，保留落点在当前区间内的小数部分。
        var group = new List<CardModel>(pool.Length);
        double local = position - index;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i].Rarity != selected.Rarity)
                continue;
            if (i < index)
                local++;
            group.Add(pool[i]);
        }
        if (group.Count == 1)
            return selected;

        var scores = table.Measure(player.Deck.Cards);
        var odds = Distribution(table, scores, group, Settings.Current.Intensity);
        for (int i = 0; i < odds.Length; i++)
        {
            local -= odds[i];
            if (local < 0)
                return group[i];
        }
        return group[^1];
    }

    // 每张牌的原概率记作一个单位，同组概率总量等于候选数。
    internal static double[] Distribution(TagTable table, double[] scores, IReadOnlyList<CardModel> group, Strength level)
    {
        var (factor, floor) = Parameters(level);
        var odds = new Odds[group.Count];
        double sum = 0;
        for (int i = 0; i < group.Count; i++)
        {
            var (score, protect) = table.Match(group[i], scores);
            double weight = 1 + factor * score;
            odds[i] = new Odds(weight, protect ? Math.Min(1, floor * weight) : 0);
            sum += weight;
        }

        var result = new double[group.Count];
        if (odds.All(o => o.Weight == odds[0].Weight))
        {
            Array.Fill(result, 1.0);
            return result;
        }

        // 锁定触底的牌后，剩余牌的比例只会下降，直至全部满足下限。
        double remaining = group.Count;
        while (sum > 0)
        {
            double scale = remaining / sum;
            bool changed = false;
            for (int i = 0; i < odds.Length; i++)
            {
                var item = odds[i];
                if (result[i] != 0 || scale * item.Weight >= item.Minimum)
                    continue;
                result[i] = item.Minimum;
                sum -= item.Weight;
                remaining -= item.Minimum;
                changed = true;
            }
            if (changed)
                continue;

            for (int i = 0; i < odds.Length; i++)
                if (result[i] == 0)
                    result[i] = scale * odds[i].Weight;
            break;
        }
        return result;
    }
}
