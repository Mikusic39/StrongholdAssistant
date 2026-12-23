using System.Text.Json;
using System.Text.Json.Serialization;

namespace StrongholdAssistant.LiveHeadless;

/// <summary>
/// 与 AL fork 的 src/guidance/canonical.ts 输出对齐的 CanonicalLiveState v0。
/// 额外输入（目标盟约、影子商店、回合动作历史等）放在可选的 Context 扩展里。
/// </summary>
public sealed record CanonicalLiveState
{
    public string? SchemaVersion { get; init; }
    public CanonicalMeta Meta { get; init; } = new();
    public CanonicalUnits Units { get; init; } = new();
    public CanonicalSummon[] Summons { get; init; } = [];
    public CanonicalBond[] Bonds { get; init; } = [];
    public CanonicalShopCell[] Shop { get; init; } = [];
    public CanonicalHistoryEntry[] History { get; init; } = [];
    public CanonicalContext? Context { get; init; }
}

public sealed record CanonicalMeta
{
    public string? GameVersion { get; init; }
    public string? DataVersion { get; init; }
    public string? ModeId { get; init; }
    public string? MapId { get; init; }
    public int? Round { get; init; }
    public int? Hp { get; init; }
    public int? InitialHp { get; init; }
    public int? DeployCap { get; init; }
    public int? Gold { get; init; }
    public int? Level { get; init; }
    public int? Price { get; init; }
    public string? StrategyId { get; init; }
    public string? BossId { get; init; }
}

public sealed record CanonicalUnits
{
    public CanonicalUnit[] Board { get; init; } = [];
    public CanonicalUnit[] Bench { get; init; } = [];
}

public sealed record CanonicalUnit
{
    public int Uid { get; init; }
    public string? CharId { get; init; }
    public string? Name { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Dir { get; init; }
    public bool Elite { get; init; }
    public string[] Items { get; init; } = [];
    public bool[] ItemElites { get; init; } = [];
    public JsonElement? Loadout { get; init; }
}

public sealed record CanonicalSummon
{
    public int OwnerUid { get; init; }
    public string? OwnerChessId { get; init; }
    public string? OwnerCharId { get; init; }
    public string? OwnerName { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Dir { get; init; }
}

public sealed record CanonicalBond
{
    public string? Id { get; init; }
    public int Count { get; init; }
    public int Tier { get; init; }
    public int Layers { get; init; }
    public bool Active { get; init; }
    public bool? Incomplete { get; init; }
}

/// <summary>AL ViewState.shop 的 ShopCell 原样字段。</summary>
public sealed record CanonicalShopCell
{
    public int I { get; init; }
    public string? N { get; init; }
    public int P { get; init; }
    public int? Lv { get; init; }
    public bool Lock { get; init; }
    public int? Chess { get; init; }
    public string? Kind { get; init; }
    public string? Av { get; init; }
    public int? Tier { get; init; }
    public string? StandInFor { get; init; }
}

public sealed record CanonicalHistoryEntry
{
    public int Round { get; init; }
    public int? Hp { get; init; }
    public int? MaxHp { get; init; }
    public int Kills { get; init; }
    public int Leaks { get; init; }
    public int Loss { get; init; }
}

/// <summary>高雅运营所需的额外上下文；后续可由 AL 的 LiveShopTracker / 目标阵容选择器填充。</summary>
public sealed record CanonicalContext
{
    public CanonicalTargets? Targets { get; init; }
    public CanonicalShopSlot[]? ShopSlots { get; init; }
    public int? EquipmentSlot { get; init; }
    public int? Actions { get; init; }
    public int? Buys { get; init; }
    public int? Refreshes { get; init; }
    public bool? RoundActionsComplete { get; init; }
    public int? RefreshCost { get; init; }
    public bool? Frozen { get; init; }
    public string[]? Enemies { get; init; }
    public int?[]? Losses { get; init; }
    public int?[]? Leaks { get; init; }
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

public sealed record CanonicalTargets
{
    public string? MainCovenant { get; init; }
    public string? SecondCovenant { get; init; }
}
