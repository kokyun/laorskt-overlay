namespace LaorsktOverlay;

public sealed record OptionDef(string Key, string Label, double Prob, int Tier, string Tag);

public sealed record GradeDef(string Key, string Label, double Prob, int Tier, string Tag);

public sealed record SlotInput(string OptKey, string GrdKey, string RawOptText = "", string RawGrdText = "");

public sealed record RerollTarget(
    int RowIndex,
    string Kind, // "opt" | "grd"
    string Label,
    string Current,
    int RecPct
);

public sealed record EvaluationResult(
    string Verdict, // "bis" | "reroll" | "maybe" | "reinfuse"
    string VerdictLabel,
    string Tier, // "SSS" | "SS" | "S" | "A" | "B" | "C"
    double ExpectedRolls,
    double ExpectedValueGold,
    IReadOnlyList<RerollTarget> RerollTargets
);

public sealed class OverlayConfig
{
    public int RegionX { get; set; }
    public int RegionY { get; set; }
    public int RegionWidth { get; set; }
    public int RegionHeight { get; set; }
    public string Mode { get; set; } = "accessory"; // "accessory" | "relic"
    public double AccessoryCorePrice { get; set; } = 239;
    public double RelicCorePrice { get; set; } = 683;
    public int AutoHideSeconds { get; set; } = 6;
    public bool HasRegion => RegionWidth >= 80 && RegionHeight >= 40;
}
