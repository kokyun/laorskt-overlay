namespace LaorsktOverlay;

/// <summary>
/// 웹(public/magic.js)과 100% 동일한 마력주입 확률 분포·판정·등급·리롤 추천 계산기.
/// </summary>
public static class MagicEvaluator
{
    public static readonly IReadOnlyList<OptionDef> Options =
    [
        new("skill_power", "스킬 위력", 0.045, 1, "최상"),
        new("skill_dmg", "스킬 피해", 0.070, 2, "상"),
        new("base_atk", "기본 공격력", 0.105, 3, "중"),
        new("main_stat", "힘/민/지", 0.180, 4, "하"),
        new("max_mp", "최대 마나", 0.200, 5, "최하"),
        new("pdef", "물리 방어력", 0.200, 5, "최하"),
        new("mdef", "마법 방어력", 0.200, 5, "최하"),
    ];

    public static readonly IReadOnlyList<GradeDef> Grades =
    [
        new("t1", "최상급", 0.055, 1, "최상"),
        new("t2", "상급", 0.105, 2, "상"),
        new("t3", "중급", 0.240, 3, "중"),
        new("t4", "하급", 0.280, 4, "하"),
        new("t5", "최하급", 0.320, 5, "최하"),
    ];

    private static readonly Dictionary<string, OptionDef> OptByKey = Options.ToDictionary(o => o.Key);
    private static readonly Dictionary<string, GradeDef> GrdByKey = Grades.ToDictionary(g => g.Key);

    private static readonly Dictionary<int, double> OptProbByTier = new()
    {
        [1] = 0.045, [2] = 0.070, [3] = 0.105, [4] = 0.180, [5] = 0.600
    };
    private static readonly Dictionary<int, double> OptScoreByTier = new()
    {
        [1] = 4.0, [2] = 3.0, [3] = 1.5, [4] = 0.7, [5] = 0.0
    };
    private static readonly Dictionary<int, double> GrdProbByTier = new()
    {
        [1] = 0.055, [2] = 0.105, [3] = 0.240, [4] = 0.280, [5] = 0.320
    };
    private static readonly Dictionary<int, double> GrdScoreByTier = new()
    {
        [1] = 3.5, [2] = 2.5, [3] = 1.0, [4] = 0.4, [5] = 0.0
    };

    private static readonly List<(int ScoreInt, double Prob)> ScoreDist = BuildScoreDist();

    private static List<(int ScoreInt, double Prob)> BuildScoreDist()
    {
        var lineDist = new Dictionary<int, double>();
        for (int ot = 1; ot <= 5; ot++)
        {
            for (int gt = 1; gt <= 5; gt++)
            {
                int sc = (int)Math.Round((OptScoreByTier[ot] + GrdScoreByTier[gt]) * 10);
                lineDist[sc] = lineDist.GetValueOrDefault(sc) + OptProbByTier[ot] * GrdProbByTier[gt];
            }
        }

        var dist = new Dictionary<int, double> { [0] = 1.0 };
        for (int k = 0; k < 3; k++)
        {
            var next = new Dictionary<int, double>();
            foreach (var (s1, p1) in dist)
            {
                foreach (var (s2, p2) in lineDist)
                {
                    int ns = s1 + s2;
                    next[ns] = next.GetValueOrDefault(ns) + p1 * p2;
                }
            }
            dist = next;
        }

        return dist.Select(kv => (kv.Key, kv.Value)).ToList();
    }

    public static EvaluationResult Evaluate(IReadOnlyList<SlotInput> slots, double corePriceGold)
    {
        int t1 = 0;
        int t2Plus = 0;
        int optT2Plus = 0;
        int totalScoreInt = 0;

        foreach (var sl in slots)
        {
            var o = OptByKey.GetValueOrDefault(sl.OptKey) ?? Options[^1];
            var g = GrdByKey.GetValueOrDefault(sl.GrdKey) ?? Grades[^1];
            if (o.Tier == 1) t1++;
            if (o.Tier <= 2) { t2Plus++; optT2Plus++; }
            if (g.Tier == 1) t1++;
            if (g.Tier <= 2) t2Plus++;
            totalScoreInt += (int)Math.Round((OptScoreByTier[o.Tier] + GrdScoreByTier[g.Tier]) * 10);
        }

        double pAtLeast = 0;
        foreach (var (s, p) in ScoreDist)
        {
            if (s >= totalScoreInt) pAtLeast += p;
        }
        double equivProb = Math.Clamp(pAtLeast, 1e-9, 1.0);
        double expectedRolls = 1.0 / equivProb;
        double expectedValue = expectedRolls * Math.Max(1.0, corePriceGold);

        bool isStrongReroll = t2Plus >= 3 && (t1 >= 2 || optT2Plus >= 2);
        bool isMaybe =
            (t1 >= 2 && t2Plus < 3) ||
            (optT2Plus >= 2 && t2Plus < 3) ||
            (optT2Plus == 1 && t1 >= 1 && t2Plus >= 3);

        string verdict = "reinfuse";
        string label = "재주입";
        if (t2Plus == 6)
        {
            verdict = "bis";
            label = "종결";
        }
        else if (isStrongReroll)
        {
            verdict = "reroll";
            label = "리롤 추천";
        }
        else if (isMaybe)
        {
            verdict = "maybe";
            label = "애매 (비추)";
        }

        // 예상 가치(기대 시도수)와 항상 같은 방향으로 단조 일치 (SSS: 최상3+상3 이상 10만회+)
        string tier = "C";
        if (expectedRolls >= 100_000) tier = "SSS";
        else if (expectedRolls >= 5_000) tier = "SS";
        else if (expectedRolls >= 250) tier = "S";
        else if (expectedRolls >= 30) tier = "A";
        else if (expectedRolls >= 7) tier = "B";

        var targets = new List<RerollTarget>();
        if (verdict is "reroll" or "maybe")
        {
            const double pValidOpt = 0.045 + 0.070;
            const double pValidGrd = 0.055 + 0.105;
            static double TierWeight(int t) => t >= 5 ? 1.5 : t == 4 ? 1.25 : 1.0;

            var raw = new List<(int Idx, string Kind, string Label, string Current, double Weight)>();
            for (int i = 0; i < slots.Count; i++)
            {
                var o = OptByKey.GetValueOrDefault(slots[i].OptKey) ?? Options[^1];
                var g = GrdByKey.GetValueOrDefault(slots[i].GrdKey) ?? Grades[^1];
                if (o.Tier >= 3)
                {
                    raw.Add((i, "opt", $"{i + 1}줄 옵션", o.Label, (1.0 / pValidOpt) * TierWeight(o.Tier)));
                }
                if (g.Tier >= 3)
                {
                    raw.Add((i, "grd", $"{i + 1}줄 등급", g.Label, (1.0 / pValidGrd) * TierWeight(g.Tier)));
                }
            }

            double totalW = raw.Sum(x => x.Weight);
            if (totalW > 0)
            {
                targets = raw
                    .OrderByDescending(x => x.Weight)
                    .Select(x => new RerollTarget(x.Idx, x.Kind, x.Label, x.Current, (int)Math.Round((x.Weight / totalW) * 100)))
                    .ToList();
            }
        }

        return new EvaluationResult(verdict, label, tier, expectedRolls, expectedValue, targets);
    }

    public static string FormatGold(double gold)
    {
        long n = (long)Math.Round(gold);
        if (n >= 100_000_000) return $"{n / 100_000_000.0:0.00}억 G";
        if (n >= 10_000) return $"{Math.Round(n / 10_000.0):N0}만 G";
        return $"{n:N0} G";
    }
}
