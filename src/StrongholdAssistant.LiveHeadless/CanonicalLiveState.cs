using System.Text.Json.Serialization;

namespace StrongholdAssistant.LiveHeadless;

public sealed record CanonicalLiveState
{
    public CanonicalMeta Meta { get; init; } = new();
    public CanonicalShop Shop { get; init; } = new();
    public CanonicalUnit[] Units { get; init; } = [];
    public CanonicalBond[] Bonds { get; init; } = [];
    public CanonicalTargets Targets { get; init; } = new();
}

public sealed record CanonicalMeta
{
    public string? GameVersion { get; init; }
    public string? DataVersion { get; init; }
    public string? ModeId { get; init; }
    public string? MapId { get; init; }
    public int? Round { get; init; }
    public string? StrategyId { get; init; }
    public string? BossId { get; init; }
    public string[] Enemies { get; init; } = [];
    public int? Hp { get; init; }
    public int? InitialHp { get; init; }
    public int? Money { get; init; }
    public int? Level { get; init; }
    public int? UpgradeCost { get; init; }
    public int? RefreshCost { get; init; }
    public bool? Frozen { get; init; }
}

public sealed record CanonicalShop
{
    public CanonicalShopSlot[] Slots { get; init; } = [];
    public int? EquipmentSlot { get; init; }
    public int Actions { get; init; }
    public int Buys { get; init; }
    public int Refreshes { get; init; }
    public bool RoundActionsComplete { get; init; }
    public int?[] Losses { get; init; } = [];
    public int?[] Leaks { get; init; } = [];
}

public sealed record CanonicalShopSlot
{
    public int Slot { get; init; }
    public string? Kind { get; init; }
    public string? CardId { get; init; }
    public int? Tier { get; init; }
    public int? Price { get; init; }
    public bool? Bought { get; init; }
}

public sealed record CanonicalUnit
{
    public string? Zone { get; init; }
    public int? Col { get; init; }
    public int? Row { get; init; }
    public string? CharId { get; init; }
    public int? Tier { get; init; }
    public bool? Elite { get; init; }
    public string? Dir { get; init; }
    public CanonicalEquipment[]? Equipment { get; init; }
}

public sealed record CanonicalEquipment
{
    public string? Id { get; init; }
    public bool? Elite { get; init; }
}

public sealed record CanonicalBond
{
    public string? ProductId { get; init; }
    public bool? Incomplete { get; init; }
    public int? Level { get; init; }
    public int? Layers { get; init; }
    public int? Count { get; init; }
}

public sealed record CanonicalTargets
{
    public string? MainCovenant { get; init; }
    public string? SecondCovenant { get; init; }
}
